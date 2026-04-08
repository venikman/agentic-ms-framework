# Lesson 02 - Generative AI Techniques

F# implementations of the four sub-parts from:
- https://github.com/microsoft/Generative-AI-for-beginners-dotnet/tree/main/02-GenerativeAITechniques

## Structure

- `Common/`
  - shared LM Studio OpenAI-compatible client setup
  - shared chat helpers
  - shared lesson runner for consistent headers and error handling
- `Part01.TextCompletionsChat/`
- `Part02.StreamingStructuredOutput/`
- `Part03.FunctionCalling/`
- `Part04.MiddlewarePipeline/`

## Solution

- `src/Lesson02.GenerativeAITechniques/Lesson02.GenerativeAITechniques.slnx`

Open that solution if you want to work on lesson 02 in isolation.

## Run

```bash
dotnet run --project src/Lesson02.GenerativeAITechniques/Part01.TextCompletionsChat
dotnet run --project src/Lesson02.GenerativeAITechniques/Part02.StreamingStructuredOutput
dotnet run --project src/Lesson02.GenerativeAITechniques/Part03.FunctionCalling
dotnet run --project src/Lesson02.GenerativeAITechniques/Part04.MiddlewarePipeline
```

## LM Studio configuration

Optional environment variables:

```bash
export LM_STUDIO_ENDPOINT="http://localhost:1234"
export LM_STUDIO_API_KEY="lm-studio"
export LM_STUDIO_MODEL="qwen/qwen3-coder-next"
```

Model selection works like this:

1. use `LM_STUDIO_MODEL` if set
2. otherwise prefer `qwen/qwen3-coder-next`
3. otherwise fall back to the first loaded LM Studio model

`qwen/qwen3-coder-next` is preferred for lesson 02 because it behaves better in this local setup for:
- multi-turn chat
- structured output
- function calling

## Notes

- Part 1 uses `ChatOptions.Instructions` as the practical system message in this LM Studio setup.
- Part 2 uses Microsoft.Extensions.AI structured output support.
- Part 3 uses `AIFunctionFactory` and `UseFunctionInvocation()`.
- Part 4 shows a middleware pipeline with caching plus custom timing telemetry.
