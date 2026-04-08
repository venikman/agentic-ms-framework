open System
open Lesson02.Common

type Sentiment =
    | Positive = 0
    | Negative = 1
    | Neutral = 2

type SentimentAnalysis() =
    member val ReviewSentiment = Sentiment.Neutral with get, set
    member val ConfidenceScore = 0.0 with get, set

[<EntryPoint>]
let main _ =
    LessonPart.runMain "Lesson 02 / Part 2 - Streaming and Structured Output" (fun resolved ->
        task {
            printfn "\n1) Streaming response"
            printf "Assistant  : "

            let! streamedResponse =
                ChatHelpers.streamToResponse
                    resolved.Client
                    "Explain why streaming responses feel better to users in one short sentence."
                    None
                    Console.Write

            printfn "\n\nFull text  : %s" (Text.clean streamedResponse.Text)

            printfn "\n2) Structured output"

            let! sentiment =
                ChatHelpers.getStructuredResponse<Sentiment>
                    resolved.Client
                    "What's the sentiment of this review? I love this product."
                    true
                    None

            printfn "Enum result: %A" sentiment.Result
            printfn "Raw JSON   : %s" (Text.clean sentiment.Text)

            let! analysis =
                ChatHelpers.getStructuredResponse<SentimentAnalysis>
                    resolved.Client
                    "Analyze the sentiment of this review: I love this product."
                    true
                    None

            printfn "\nTyped result"
            printfn "Sentiment  : %A" analysis.Result.ReviewSentiment
            printfn "Confidence : %.2f" analysis.Result.ConfidenceScore
            printfn "Raw JSON   : %s" (Text.clean analysis.Text)
        })
