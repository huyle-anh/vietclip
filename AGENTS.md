# VietClip repository rules

These rules apply to every directory in this repository.

## Commit authorization

Only create or amend a commit when the user explicitly requests it for the current changes. A previous request to commit does not authorize future commits. Otherwise, leave changes uncommitted for review.

## Language and comments

- Write all documentation, commit messages, pull request descriptions, issue comments, and review comments in English.
- Source code, tests, scripts, configuration files, and markup must contain no comments. This includes inline comments, block comments, XML documentation comments, and commented-out code.
- Use descriptive names and small functions. Put explanations of design decisions and non-obvious behavior in English documentation outside the code.
- Preserve required directives such as PowerShell `#Requires`. Keep user-facing strings in their intended language, including Vietnamese.

## Commit messages

Use Conventional Commits for every new commit. Follow this subject format.

```text
<type>(<scope>): <summary>
```

- Choose one lowercase type from `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, or `revert`.
- Use a short lowercase scope such as `engine`, `popup`, `selection`, or `installer`. Omit the scope and parentheses for repository-wide changes.
- Start the summary with a lowercase imperative verb. Describe the change precisely. Keep the entire subject within 72 characters and omit the final period.
- Separate an optional body from the subject with a blank line. Explain why the change is needed and mention any important compatibility or migration details.
- For a breaking change, place `!` immediately before the colon and include a `BREAKING CHANGE:` footer describing the impact and required migration.

### Examples

```text
feat(popup): add a button to copy the translation
fix(engine): discard stale translation results
build(installer): bundle the Node.js runtime
ci(windows): verify the packaged engine dependencies
docs: define repository contribution rules
```

## Workflow for explicitly requested commits

1. Review `git status --short` and `git diff`. Keep each commit focused on one logical change and preserve unrelated work.
2. Run the checks relevant to the change. Use `node engine/test.mjs` for engine changes and `./build.ps1 -TestModel` on Windows for packaging or model integration changes. Report any checks that failed or could not run.
3. Stage only the intended files or hunks. Exclude secrets, local settings, downloaded models, dependencies, and generated build artifacts.
4. Inspect `git diff --cached` and run `git diff --cached --check`. Resolve whitespace errors before committing.
5. Commit using the format above. Check `git status --short --branch` and report the commit hash. Distinguish a local commit from a successful push.
