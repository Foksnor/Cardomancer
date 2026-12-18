# Coding standards

Short rules for C# and Godot code in this repo. A reviewer can judge a change against them.

## Reuse first

- Before writing a new method, helper or data type, search all scripts in `core/src/` and `src/` for one that already does the job. Use it or extend it.
- Do not copy a method into another script. If two scripts need it, move it somewhere both can use.

## One place for each rule

- The same rule or data shape lives in one place. If a rule changes, there is one line to change.
- Examples: card text and reminder terms live in `CardText`, tooltip colors and sizes in `TooltipStyle`, icons in `IconLibrary`, and game rules in `core/src/`.

## Small, clear methods

- Make methods small and focused.
- Name each method for what it does, so a reader does not need a comment to know its job.
- Keep one job per method. Split a method when its name would need "and".

## Rules in core, view in src

- Game rules and state changes live in `core/src/`. `core/src/` holds no Godot types.
- View, layout, drawing, animation and input live in `src/`. The view reads state and shows it; it does not decide rules.
- If the view needs a decision, add a method in `core/src/` or `CardText` instead of doing the rule in the view.

## No excess code

- Write only what the change needs.
- No unused parameters, fields, hooks, flags, interfaces or abstractions for a future feature.
- Do not add an option when the repo has only one use for it.
- Delete dead code that the change makes unused.

## Refactor when it helps

- If a new feature is cleaner when shared code moves to a place more scripts can use, do that small refactor in the same change.
- Keep the refactor small and in scope. Do not rewrite unrelated code.

## Comments and style

- Prefer readable code over comments. Add a comment only to explain a non-obvious "why", never to repeat what the code says.
- Match the existing style, naming and nullability of nearby code.
- Keep the build at 0 warnings and 0 errors. Add headless tests for rule changes.
