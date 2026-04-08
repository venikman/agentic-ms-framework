open Cli
open LmStudio

[<EntryPoint>]
let main argv =
    (task {
        match Cli.parse argv with
        | Error message ->
            eprintfn "%s\n\n%s" message Cli.helpText
            return 1
        | Ok Help ->
            printfn "%s" Cli.helpText
            return 0
        | Ok (Run options) ->
            match LmStudio.loadSettings options.SystemPrompt with
            | Error message ->
                eprintfn "%s" message
                return 1
            | Ok settings ->
                let! result = LmStudio.run settings options.Prompt

                match result with
                | Error message ->
                    eprintfn "%s" message
                    return 1
                | Ok answer ->
                    printfn "Lesson 01 - Introduction to Generative AI"
                    printfn "Model: %s" answer.Model
                    printfn "\nPrompt:\n%s" options.Prompt
                    printfn "\nAssistant:\n%s" answer.Text
                    return 0
    }).GetAwaiter().GetResult()
