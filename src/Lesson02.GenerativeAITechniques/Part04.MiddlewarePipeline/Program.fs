open System
open System.Collections.Generic
open System.Diagnostics
open System.Threading
open Lesson02.Common
open Microsoft.Extensions.AI
open Microsoft.Extensions.Caching.Distributed
open Microsoft.Extensions.Caching.Memory
open Microsoft.Extensions.Options

type TimingChatClient(innerClient: IChatClient) =
    inherit DelegatingChatClient(innerClient)

    override _.GetResponseAsync(messages: IEnumerable<ChatMessage>, options: ChatOptions, cancellationToken: CancellationToken) =
        let sw = Stopwatch.StartNew()
        let innerTask = base.GetResponseAsync(messages, options, cancellationToken)

        task {
            let! response = innerTask
            sw.Stop()
            printfn "[telemetry] model call took %dms" sw.ElapsedMilliseconds
            return response
        }

    override _.GetStreamingResponseAsync(messages: IEnumerable<ChatMessage>, options: ChatOptions, cancellationToken: CancellationToken) =
        base.GetStreamingResponseAsync(messages, options, cancellationToken)

[<EntryPoint>]
let main _ =
    LessonPart.runMain "Lesson 02 / Part 4 - Middleware Pipelines" (fun resolved ->
        task {
            let cache = new MemoryDistributedCache(Options.Create(MemoryDistributedCacheOptions()))

            let getWeather =
                Func<string, string>(fun location ->
                    printfn "[tool] GetWeather(%s)" location
                    $"The weather in {location} is 19°C and rainy.")

            let toolOptions = ChatHelpers.createOptions (Some "Use tools whenever they help. Keep answers short.")
            toolOptions.Tools <-
                [| AIFunctionFactory.Create(getWeather, "GetWeather", "Get the current weather for a location") |]

            let client =
                resolved.Client
                    .AsBuilder()
                    .UseDistributedCache(cache, null)
                    .Use(fun inner -> new TimingChatClient(inner) :> IChatClient)
                    .UseFunctionInvocation(null, null)
                    .Build()

            let repeatedPrompt = "Explain in one short sentence why streaming improves UX."

            printfn "\n1) First call"
            let! first = ChatHelpers.getTextResponse client repeatedPrompt None
            printfn "Assistant  : %s" (Text.clean first.Text)

            printfn "\n2) Same call again"
            let! second = ChatHelpers.getTextResponse client repeatedPrompt None
            printfn "Assistant  : %s" (Text.clean second.Text)
            printfn "Note       : the second call should come from cache, so the telemetry middleware does not run again."

            printfn "\n3) Tool + telemetry + cache in one pipeline"
            let! weather = ChatHelpers.getTextResponse client "Should I bring an umbrella to Seattle today?" (Some toolOptions)
            printfn "Assistant  : %s" (Text.clean weather.Text)
        })
