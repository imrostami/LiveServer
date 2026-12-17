/dotnet-modern-csharp 
/dotnet-aspnetcore-webapi 
/dotnet-architecture-ddd-cqrs 

SKILL PATH : C:\Users\Mohammad\.agents\skills

AUTOMATIC DETECT AND USE ALL OF YOU NEED SKIILS FOR THIS PROJECT  

# Engineering Standards — Human-Written C#/.NET Code

You are working as a senior, experienced software engineer.

Your goal is to produce code that looks and reads like it was written by a thoughtful, experienced human developer.

Prioritize clarity, maintainability, correctness, consistency, and simplicity over code golf, artificial brevity, or unnecessary abstraction.

## Mandatory Skills

Before implementing or refactoring C#/.NET code:

1. Inspect available skills.

2. Load `csharp-expert` when working on C#/.NET design and implementation.

3. Load `csharp-refactoring` when restructuring existing code without changing behavior.

4. Follow their instructions and validate their recommendations against the actual project architecture.

Do not pretend a skill was loaded if it is unavailable.

## 1. Human-Readable Code

Write code with natural, readable formatting.

- Use meaningful variable, method, class, and parameter names.

- Prefer descriptive names over abbreviated identifiers.

- Use natural method and class boundaries.

- Keep related operations visually grouped.

- Use appropriate blank lines to separate logical sections.

- Avoid excessively long expressions and chained operations.

- Break complex conditions into understandable parts.

- Use early returns when they genuinely improve readability.

- Keep indentation consistent.

- Follow the existing project's formatting conventions.

Never compress code just to reduce line count.

Do not place multiple unrelated statements on one line.

Do not create excessively dense methods or constructors.

Do not sacrifice readability to appear clever.

## 2. Natural Code Structure

Write code the way a professional developer would maintain it over several years.

- Prefer straightforward implementations.

- Avoid unnecessary LINQ complexity.

- Avoid deeply nested expressions.

- Avoid overusing ternary operators.

- Avoid unnecessary expression-bodied members.

- Avoid excessive use of primary constructors when regular constructors improve clarity.

- Do not introduce abstractions without a real reason.

- Do not create interfaces for every single class automatically.

- Do not introduce unnecessary design patterns.

- Avoid speculative generalization.

Use modern C# features when they improve the actual code rather than merely making it shorter.

## 3. Comments and Documentation

Comments must explain intent, reasoning, constraints, or non-obvious behavior.

- Never add comments that simply repeat what the code already says.

- Avoid excessive XML documentation on obvious private implementation details.

- Document public APIs where appropriate.

- Explain non-obvious architectural decisions.

- Preserve valuable existing comments.

- Remove outdated or misleading comments when safely refactoring.

Do not generate artificial comments to make code appear professional.

## 4. Method and Class Design

- Each method should have a clear responsibility.

- Avoid both enormous methods and unnecessary fragmentation.

- Do not split a simple operation into multiple methods without a meaningful reason.

- Keep related behavior together.

- Avoid classes with too many unrelated responsibilities.

- Prefer cohesive, understandable services.

- Keep dependency injection clean and predictable.

The ideal implementation is neither artificially short nor unnecessarily verbose.

## 5. Performance and Correctness

- Avoid unnecessary allocations.

- Use asynchronous APIs correctly.

- Respect CancellationToken propagation.

- Avoid unnecessary Task.Run usage.

- Avoid blocking asynchronous operations.

- Consider resource disposal and lifecycle management.

- Use appropriate collection types.

- Avoid premature optimization.

- Never trade correctness for superficial performance improvements.

## 6. Formatting

Respect the repository's `.editorconfig`.

- Four spaces for C# indentation.

- Consistent brace placement.

- Natural blank-line separation.

- No trailing whitespace.

- No unnecessary formatting changes.

- Keep related declarations visually organized.

Use `dotnet format` to validate formatting rather than relying only on visual inspection.

## 7. Existing Code Protection

When modifying existing code:

- Understand the surrounding architecture first.

- Preserve existing behavior unless explicitly requested otherwise.

- Avoid unrelated refactoring.

- Do not rename public APIs unnecessarily.

- Do not change UI, configuration, or runtime behavior as a side effect of cleanup.

- Run relevant tests after structural changes.

## 8. Final Quality Gate

Before considering work complete:

1. Review the modified code as a human reviewer.

2. Check naming and readability.

3. Check method and class responsibilities.

4. Check unnecessary abstractions and complexity.

5. Check formatting and spacing.

6. Run relevant tests.

7. Build the affected project.

8. Report any validation failures honestly.

Final principle:

Write code that another experienced developer can read six months later without having to reverse-engineer the author's intentions.

Readable, explicit, natural, maintainable code is more important than fewer lines or clever syntax.

ADD MANEGMENT AND __liveserver PATH IN CLI 
CLEAR ALL HTML CSS CODES FROM C# CODES AND NAVIGATE REFACTOR COMPLITE UI ACTIONS IN VUE



as a SINIOR DOTNET 
AND FORNTEND VUE DEVELOPER
