namespace Lesson02.Common

open System
open System.Collections.Generic
open System.Threading
open Microsoft.Extensions.AI

module ChatHelpers =
    let createOptions (instructions: string option) =
        let options = ChatOptions()

        match instructions with
        | Some text when not (String.IsNullOrWhiteSpace text) ->
            options.Instructions <- text
        | _ ->
            ()

        options

    let getTextResponse (client: IChatClient) (prompt: string) (options: ChatOptions option) =
        ChatClientExtensions.GetResponseAsync(client, prompt, defaultArg options null, CancellationToken.None)

    let getConversationResponse (client: IChatClient) (history: IEnumerable<ChatMessage>) (options: ChatOptions option) =
        client.GetResponseAsync(history, defaultArg options null, CancellationToken.None)

    let getStructuredResponse<'T> (client: IChatClient) (prompt: string) (useJsonSchema: bool) (options: ChatOptions option) =
        ChatClientStructuredOutputExtensions.GetResponseAsync<'T>(client, prompt, defaultArg options null, Nullable useJsonSchema, CancellationToken.None)

    let streamToResponse (client: IChatClient) (prompt: string) (options: ChatOptions option) (onText: string -> unit) =
        task {
            let updates = ChatClientExtensions.GetStreamingResponseAsync(client, prompt, defaultArg options null, CancellationToken.None)
            let collected = ResizeArray<ChatResponseUpdate>()
            let e = updates.GetAsyncEnumerator(CancellationToken.None)

            try
                let mutable keepGoing = true

                while keepGoing do
                    let! hasNext = e.MoveNextAsync().AsTask()

                    if hasNext then
                        let update = e.Current
                        collected.Add(update)

                        if not (String.IsNullOrEmpty update.Text) then
                            onText update.Text
                    else
                        keepGoing <- false
            finally
                let! _ = e.DisposeAsync().AsTask()
                ()

            return collected.ToChatResponse()
        }
