# Lesson 01 in F# with LM Studio

A minimal F# implementation of [Lesson 01: Introduction to Generative AI for .NET Developers](https://github.com/microsoft/Generative-AI-for-beginners-dotnet/blob/main/01-IntroductionToGenerativeAI/readme.md).

This version is intentionally simple so the code stays focused on the main lesson:

- send a prompt
- get a response
- use ordinary .NET code

## Structure

- `src/Lesson01.IntroductionToGenerativeAI/Cli.fs` - tiny CLI parsing
- `src/Lesson01.IntroductionToGenerativeAI/LmStudio.fs` - LM Studio HTTP call and model discovery
- `src/Lesson01.IntroductionToGenerativeAI/Program.fs` - small lesson-focused entry point

`Program.fs` is now just orchestration, so the main learning path is easier to see.

## What it calls

The sample sends this request to LM Studio:

```json
{
  "model": "...",
  "system_prompt": "...",
  "input": "..."
}
```

against:

```text
http://localhost:1234/api/v1/chat
```

## Requirements

- .NET SDK 10+
- LM Studio running locally
- at least one model loaded in LM Studio

## Run

Default prompt:

```bash
dotnet run --project src/Lesson01.IntroductionToGenerativeAI
```

Custom prompt:

```bash
dotnet run --project src/Lesson01.IntroductionToGenerativeAI -- \
  "Explain generative AI to a .NET developer in 3 bullet points."
```

Rhyming example:

```bash
dotnet run --project src/Lesson01.IntroductionToGenerativeAI -- \
  --system "You answer only in rhymes." \
  --prompt "What is your favorite color?"
```

## Configuration

Environment variables:

```bash
export LM_STUDIO_ENDPOINT="http://localhost:1234"
export LM_STUDIO_MODEL="google/gemma-4-26b-a4b"
export LM_STUDIO_SYSTEM_PROMPT="You are a helpful AI tutor for .NET developers."
```

Model selection works like this:

1. use `LM_STUDIO_MODEL` if set
2. otherwise auto-detect the first loaded model from `/v1/models`

## Why this matches lesson 01

Lesson 01 is mainly about the mental model:

- you do not need to train a model
- you do not need Python
- you can call an AI model the same way you call other HTTP APIs

This sample keeps that part front and center.
