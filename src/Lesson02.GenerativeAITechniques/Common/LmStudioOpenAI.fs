namespace Lesson02.Common

open System
open System.ClientModel
open System.Net.Http
open System.Text.Json
open Microsoft.Extensions.AI
open global.OpenAI

type ResolvedChatClient =
    { ModelId: string
      Endpoint: Uri
      Client: IChatClient }

module LmStudioOpenAI =
    let lesson02PreferredModels =
        [ "qwen/qwen3-coder-next"
          "google/gemma-4-26b-a4b" ]

    let private httpClient = new HttpClient()

    let private hasValue (value: string) =
        not (String.IsNullOrWhiteSpace value)

    let private envOr fallback name =
        let value = Environment.GetEnvironmentVariable(name)
        if hasValue value then value else fallback

    let private tryEnv name =
        let value = Environment.GetEnvironmentVariable(name)
        if hasValue value then Some value else None

    let private trimSuffix (suffix: string) (value: string) =
        if value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) then
            value.Substring(0, value.Length - suffix.Length)
        else
            value

    let private normalizeBaseUrl (raw: string) =
        let value =
            raw.Trim().TrimEnd('/')
            |> trimSuffix "/api/v1/chat"
            |> trimSuffix "/v1/chat/completions"
            |> trimSuffix "/v1"

        match Uri.TryCreate(value, UriKind.Absolute) with
        | true, uri -> Ok (Uri(uri.AbsoluteUri.TrimEnd('/')))
        | false, _ -> Error $"Invalid LM Studio endpoint: {raw}"

    let private tryGetProperty (name: string) (element: JsonElement) =
        let mutable value = Unchecked.defaultof<JsonElement>
        if element.TryGetProperty(name, &value) then Some value else None

    let private tryGetString name element =
        tryGetProperty name element
        |> Option.bind (fun value ->
            if value.ValueKind = JsonValueKind.String then
                value.GetString() |> Option.ofObj
            else
                None)
        |> Option.filter hasValue

    let private getLoadedModels (modelsEndpoint: Uri) =
        task {
            try
                let! response = httpClient.GetAsync(modelsEndpoint)
                let! body = response.Content.ReadAsStringAsync()

                if not response.IsSuccessStatusCode then
                    return Error $"LM Studio model discovery failed with {(int response.StatusCode)} ({response.ReasonPhrase}).\n\n{body}"
                else
                    use document = JsonDocument.Parse(body)

                    let models =
                        tryGetProperty "data" document.RootElement
                        |> Option.bind (fun data ->
                            if data.ValueKind = JsonValueKind.Array then
                                data.EnumerateArray() |> Seq.choose (tryGetString "id") |> Seq.toList |> Some
                            else
                                None)
                        |> Option.defaultValue []

                    if List.isEmpty models then
                        return Error $"No loaded model found in LM Studio at {modelsEndpoint}. Load a model or set LM_STUDIO_MODEL."
                    else
                        return Ok models
            with ex ->
                return Error $"Unable to contact LM Studio at {modelsEndpoint}. {ex.Message}"
        }

    let private chooseModel preferred loadedModels =
        match tryEnv "LM_STUDIO_MODEL" with
        | Some explicitModel ->
            explicitModel
        | None ->
            preferred
            |> List.tryFind (fun preferredModel -> loadedModels |> List.exists ((=) preferredModel))
            |> Option.orElseWith (fun () -> loadedModels |> List.tryHead)
            |> Option.defaultWith (fun () -> failwith "No model available")

    let createChatClient (preferredModels: string list) =
        task {
            let endpointText = envOr "http://localhost:1234" "LM_STUDIO_ENDPOINT"
            let apiKey = envOr "lm-studio" "LM_STUDIO_API_KEY"

            match normalizeBaseUrl endpointText with
            | Error message ->
                return Error message
            | Ok baseUrl ->
                let root = baseUrl.AbsoluteUri.TrimEnd('/')
                let modelsEndpoint = Uri(root + "/v1/models")

                let! loadedModelsResult = getLoadedModels modelsEndpoint

                match loadedModelsResult with
                | Error message ->
                    return Error message
                | Ok loadedModels ->
                    let modelId = chooseModel preferredModels loadedModels
                    let clientOptions = OpenAIClientOptions()
                    clientOptions.Endpoint <- Uri(root + "/v1")

                    let client =
                        OpenAIClient(ApiKeyCredential(apiKey), clientOptions)
                            .GetChatClient(modelId)
                            .AsIChatClient()

                    return
                        Ok
                            { ModelId = modelId
                              Endpoint = clientOptions.Endpoint
                              Client = client }
        }
