module LmStudio

open System
open System.Net.Http
open System.Text
open System.Text.Json

type Settings =
    { ChatEndpoint: Uri
      ModelsEndpoint: Uri
      PreferredModel: string option
      SystemPrompt: string }

type Answer =
    { Model: string
      Text: string }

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
    | true, uri ->
        Ok (Uri(uri.AbsoluteUri.TrimEnd('/')))
    | false, _ ->
        Error $"Invalid LM Studio endpoint: {raw}"

let private tryGetProperty (name: string) (element: JsonElement) =
    let mutable value = Unchecked.defaultof<JsonElement>

    if element.TryGetProperty(name, &value) then
        Some value
    else
        None

let private tryGetString name element =
    tryGetProperty name element
    |> Option.bind (fun value ->
        if value.ValueKind = JsonValueKind.String then
            value.GetString() |> Option.ofObj
        else
            None)
    |> Option.filter hasValue

let loadSettings (systemPromptOverride: string option) =
    let endpointText = envOr "http://localhost:1234" "LM_STUDIO_ENDPOINT"

    let systemPrompt =
        match systemPromptOverride with
        | Some value when hasValue value -> value
        | _ -> envOr "You are a helpful AI tutor for .NET developers." "LM_STUDIO_SYSTEM_PROMPT"

    match normalizeBaseUrl endpointText with
    | Error message ->
        Error message
    | Ok baseUrl ->
        let root = baseUrl.AbsoluteUri.TrimEnd('/')

        Ok
            { ChatEndpoint = Uri(root + "/api/v1/chat")
              ModelsEndpoint = Uri(root + "/v1/models")
              PreferredModel = tryEnv "LM_STUDIO_MODEL"
              SystemPrompt = systemPrompt }

let private resolveModel (settings: Settings) =
    task {
        match settings.PreferredModel with
        | Some model ->
            return Ok model
        | None ->
            try
                let! response = httpClient.GetAsync(settings.ModelsEndpoint)
                let! body = response.Content.ReadAsStringAsync()

                if not response.IsSuccessStatusCode then
                    return Error $"LM Studio model discovery failed with {(int response.StatusCode)} ({response.ReasonPhrase}).\n\n{body}"
                else
                    use document = JsonDocument.Parse(body)

                    let model =
                        tryGetProperty "data" document.RootElement
                        |> Option.bind (fun data ->
                            if data.ValueKind = JsonValueKind.Array then
                                data.EnumerateArray() |> Seq.tryPick (tryGetString "id")
                            else
                                None)

                    match model with
                    | Some value -> return Ok value
                    | None -> return Error "No loaded model found in LM Studio. Set LM_STUDIO_MODEL or load a model in LM Studio."
            with ex ->
                return Error $"Unable to contact LM Studio at {settings.ModelsEndpoint}. {ex.Message}"
    }

let private parseMessage (body: string) =
    try
        use document = JsonDocument.Parse(body)

        let message =
            tryGetProperty "output" document.RootElement
            |> Option.bind (fun output ->
                if output.ValueKind = JsonValueKind.Array then
                    output.EnumerateArray()
                    |> Seq.tryPick (fun item ->
                        match tryGetString "type" item, tryGetString "content" item with
                        | Some itemType, Some content when itemType.Equals("message", StringComparison.OrdinalIgnoreCase) ->
                            Some content
                        | _ -> None)
                else
                    None)

        match message with
        | Some text -> Ok text
        | None -> Error $"LM Studio returned no assistant message.\n\nRaw response:\n{body}"
    with ex ->
        Error $"Unable to parse LM Studio response: {ex.Message}\n\nRaw response:\n{body}"

let run (settings: Settings) (prompt: string) =
    task {
        let! modelResult = resolveModel settings

        match modelResult with
        | Error message ->
            return Error message
        | Ok model ->
            try
                let payload =
                    {| model = model
                       system_prompt = settings.SystemPrompt
                       input = prompt |}
                    |> JsonSerializer.Serialize

                use content = new StringContent(payload, Encoding.UTF8, "application/json")
                let! response = httpClient.PostAsync(settings.ChatEndpoint, content)
                let! body = response.Content.ReadAsStringAsync()

                if not response.IsSuccessStatusCode then
                    return Error $"LM Studio returned {(int response.StatusCode)} ({response.ReasonPhrase}).\n\n{body}"
                else
                    return
                        parseMessage body
                        |> Result.map (fun text ->
                            { Model = model
                              Text = text })
            with ex ->
                return Error $"Unable to call LM Studio at {settings.ChatEndpoint}. {ex.Message}"
    }
