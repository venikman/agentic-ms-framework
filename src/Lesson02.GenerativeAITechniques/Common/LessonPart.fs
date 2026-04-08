namespace Lesson02.Common

module LessonPart =
    let private printHeader title (resolved: ResolvedChatClient) =
        printfn "%s" title
        printfn "Endpoint: %O" resolved.Endpoint
        printfn "Model   : %s" resolved.ModelId

    let run title execute =
        task {
            let! clientResult = LmStudioOpenAI.createChatClient LmStudioOpenAI.lesson02PreferredModels

            match clientResult with
            | Error message ->
                eprintfn "%s" message
                return 1
            | Ok resolved ->
                printHeader title resolved
                do! execute resolved
                return 0
        }

    let runMain title execute =
        (run title execute).GetAwaiter().GetResult()
