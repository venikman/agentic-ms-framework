open System
open Lesson02.Common
open Microsoft.Extensions.AI

[<EntryPoint>]
let main _ =
    LessonPart.runMain "Lesson 02 / Part 3 - Function Calling" (fun resolved ->
        task {
            let getWeather =
                Func<string, string>(fun location ->
                    printfn "[tool] GetWeather(%s)" location
                    $"The weather in {location} is 19°C and rainy.")

            let getCurrentTime =
                Func<string, string>(fun location ->
                    printfn "[tool] GetCurrentTime(%s)" location
                    $"The local time in {location} is 14:30.")

            let toolOptions = ChatHelpers.createOptions (Some "Use tools whenever they help. Keep answers short.")
            toolOptions.Tools <-
                [| AIFunctionFactory.Create(getWeather, "GetWeather", "Get the current weather for a location")
                   AIFunctionFactory.Create(getCurrentTime, "GetCurrentTime", "Get the current local time for a location") |]

            let client =
                resolved.Client
                    .AsBuilder()
                    .UseFunctionInvocation(null, null)
                    .Build()

            let question1 = "Should I bring an umbrella to Seattle today?"
            let! answer1 = ChatHelpers.getTextResponse client question1 (Some toolOptions)

            printfn "\n1) Single tool"
            printfn "Question   : %s" question1
            printfn "Assistant  : %s" (Text.clean answer1.Text)

            let question2 = "I'm flying to Tokyo. What's the weather there and what time is it right now?"
            let! answer2 = ChatHelpers.getTextResponse client question2 (Some toolOptions)

            printfn "\n2) Multiple tools"
            printfn "Question   : %s" question2
            printfn "Assistant  : %s" (Text.clean answer2.Text)
        })
