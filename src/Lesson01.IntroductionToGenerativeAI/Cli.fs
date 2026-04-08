module Cli

open System

type RunOptions =
    { Prompt: string
      SystemPrompt: string option }

type Command =
    | Help
    | Run of RunOptions

let private hasValue (value: string) =
    not (String.IsNullOrWhiteSpace value)

let private defaultPrompt =
    "Explain generative AI to a .NET developer in 3 short bullet points."

let helpText =
    """
Lesson 01 - Introduction to Generative AI (F# + LM Studio)

Usage:
  dotnet run --project src/Lesson01.IntroductionToGenerativeAI
  dotnet run --project src/Lesson01.IntroductionToGenerativeAI -- "What is generative AI?"
  dotnet run --project src/Lesson01.IntroductionToGenerativeAI -- --prompt "..."
  dotnet run --project src/Lesson01.IntroductionToGenerativeAI -- --system "You answer only in rhymes." --prompt "What is your favorite color?"

Notes:
  - The CLI is intentionally small so the sample stays focused on the LM Studio call.
  - Model comes from LM_STUDIO_MODEL or auto-detection from LM Studio.
  - Endpoint comes from LM_STUDIO_ENDPOINT, default http://localhost:1234
"""

let parse (argv: string array) =
    let rec loop index prompt systemPrompt positional =
        if index >= argv.Length then
            let resolvedPrompt =
                match prompt with
                | Some value when hasValue value -> value
                | _ ->
                    positional
                    |> List.rev
                    |> String.concat " "
                    |> fun value -> if hasValue value then value else defaultPrompt

            Ok
                (Run
                    { Prompt = resolvedPrompt
                      SystemPrompt = systemPrompt })
        else
            match argv[index] with
            | "-h"
            | "--help" ->
                Ok Help
            | "--prompt"
            | "--input" when index + 1 >= argv.Length ->
                Error "Missing value for --prompt/--input"
            | "--prompt"
            | "--input" ->
                loop (index + 2) (Some argv[index + 1]) systemPrompt positional
            | "--system" when index + 1 >= argv.Length ->
                Error "Missing value for --system"
            | "--system" ->
                loop (index + 2) prompt (Some argv[index + 1]) positional
            | "--model"
            | "-m" ->
                Error "The --model option was removed. Use LM_STUDIO_MODEL or let the app auto-detect the loaded model from LM Studio."
            | option when option.StartsWith("--", StringComparison.Ordinal) ->
                Error $"Unknown option: {option}"
            | value ->
                loop (index + 1) prompt systemPrompt (value :: positional)

    loop 0 None None []
