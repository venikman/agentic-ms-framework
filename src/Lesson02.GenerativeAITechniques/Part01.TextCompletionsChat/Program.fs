open System
open System.Collections.Generic
open Lesson02.Common
open Microsoft.Extensions.AI

[<EntryPoint>]
let main _ =
    LessonPart.runMain "Lesson 02 / Part 1 - Text Completions and Chat Conversations" (fun resolved ->
        task {
            let completionOptions =
                ChatHelpers.createOptions (Some "You are a helpful assistant for .NET developers. Reply in exactly one sentence.")

            let completionPrompt =
                "Answer in one short sentence: why can a .NET developer get started with generative AI quickly?"

            let! completion =
                ChatHelpers.getTextResponse
                    resolved.Client
                    completionPrompt
                    (Some completionOptions)

            printfn "\n1) One-shot completion"
            printfn "Prompt     : %s" completionPrompt
            printfn "Assistant  : %s" (Text.clean completion.Text)

            let conversationOptions =
                ChatHelpers.createOptions (Some "You are a helpful assistant. Answer in one short sentence.")

            let history = ResizeArray<ChatMessage>()
            history.Add(ChatMessage(ChatRole.User, "My name is Bruno."))

            let! firstTurn = ChatHelpers.getConversationResponse resolved.Client history (Some conversationOptions)
            history.Add(ChatMessage(ChatRole.Assistant, firstTurn.Text))
            history.Add(ChatMessage(ChatRole.User, "What is my name?"))

            let! secondTurn = ChatHelpers.getConversationResponse resolved.Client history (Some conversationOptions)

            printfn "\n2) Conversation with memory"
            printfn "User       : My name is Bruno."
            printfn "Assistant  : %s" (Text.clean firstTurn.Text)
            printfn "User       : What is my name?"
            printfn "Assistant  : %s" (Text.clean secondTurn.Text)

            printfn "\nNote: In this LM Studio setup, ChatOptions.Instructions acts as the system message."
        })
