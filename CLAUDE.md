# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Status

Freshly initialised .NET console app (single commit, "Initialised an empty console app"). `YoutubeDownload/Program.cs` is still the "Hello, World!" template; there is no architecture, test project, or README yet. Update this file as the real structure emerges.

## Layout

- `YoutubeDownload.sln` — solution at the repo root.
- `YoutubeDownload/YoutubeDownload.csproj` — the only project: `Exe`, `net10.0`, `ImplicitUsings` and `Nullable` enabled. Uses top-level statements (no `Main`/`Program` class).

## Commands

Run from the repo root (the solution) or from `YoutubeDownload/`:

```
dotnet build
dotnet run --project YoutubeDownload
```

No test project exists yet. Once one is added, run a single test with `dotnet test --filter "FullyQualifiedName~TestName"`.

## Spec-driven workflow

This repo uses GitHub Spec Kit (`.specify/`, skills in `.claude/skills/`). Always generate `spec.md`, `plan.md`, and `tasks.md` in one go: when a feature is specified, continue straight through `/speckit-plan` and `/speckit-tasks` without stopping between steps.
