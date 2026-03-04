# Functional Yahtzee Simulation (VG Grade Submission)

## Overview
This project is a fully functional, immutable Yahtzee round simulation built in C#. It demonstrates advanced functional programming patterns, strictly avoiding imperative loops and mutable state, while implementing a mathematically optimal Expected Value (EV) AI for dice selection and scoring.

## How to Run the Simulation
The project targets `.NET 9.0` to ensure compatibility with standard environments.
To run the simulation from the terminal, navigate to the project root and execute:

```bash
dotnet run
```

> **For .NET 10 Users:** If your local environment only has the .NET 10 SDK installed, please run the application using `dotnet run --roll-forward Major` to execute it smoothly.

## Functional Programming Patterns Implemented
To fulfill the core course requirements, this simulation relies heavily on functional purity and the custom monadic extensions provided in the course framework:

*   **Immutable State Management:** Uses C# `record` types (`GameState`, `ScoreCard`, `PlayerState`) with the `with` operator to return fully independent copies of the state without mutating properties.
*   **Iterative State Transformations (LINQ):** The 13-round simulation loop completely replaces standard imperative loops (like `for` or `while`) with `Enumerable.Range(1, 13).Aggregate(initialState, ...)` to functionally push the game forward.
*   **Monadic Extensions Usage:**
    *   **`.Tap()`**: Used exclusively for handling side effects, such as logging game rounds and dice rolls, without breaking the immutable evaluation chain.
    *   **`.Map()`**: Used to seamlessly transform the `GameState` and wrap state changes.
    *   **`.Fork()`**: Utilized in the main game loop via a **recursive divide-and-conquer approach** to process multiple player turns in parallel before combining their updated states back into the main `GameState`.
    *   **`FunctionalExtensions.Compose`**: Used mathematically to combine the `ExecuteRollPhase` and `ExecuteScoringPhase` into a single, pure functional pipeline.
    *   **`.Alt()`**: Implemented in the scoring phase to provide graceful, functional fallback routes in the event that the primary scoring logic targets an already-filled scorecard box.

## Advanced Features & Strategic Logic
The `YahtzeeSolver.cs` module was specifically built to satisfy the "Strategic Decision Making" and "ScoreCard Box Selection" requirements algorithmically.

### The Expected Value (EV) Dynamic Programming Solver
Rather than utilizing basic greedy algorithms (e.g., simply picking the highest immediate score available), this simulation uses a **Multi-threaded Bottom-Up Dynamic Programming (DP) Solver** to calculate the mathematically perfect Expected Value (EV) of any future turn.

1.  **Unique Permutations:** The `DiceMath.cs` helper recursively calculates all 252 unique Yahtzee dice combinations and their exact mathematical probabilities out of the 7,776 ($6^5$) total permutations.
2.  **State Masking:** The `YahtzeeSolver` pre-calculates the EV across 524,288 states (using a 19-bit mask representing 13 categories and 64 possible upper-score states).
3.  **Advanced Rolling Mechanics:** During the rolling phase, the solver evaluates all 32 possible subsets of dice to keep (from keeping 0 dice to all 5). It factors in the probability of rolling missing dice over the two remaining re-roll opportunities (three total rolls) and matches it against the EV table to select the *mathematically optimal* dice to retain.
4.  **Strategic Sacrifices:** During the scoring phase, the algorithm successfully evaluates when it is mathematically optimal to "take a 0" in an empty category (like Yahtzee or Large Straight) to preserve a higher probability of achieving the Upper Section Bonus or keeping the Chance box open for later rounds.

### Demonstration of Advanced Mechanics
The simulation correctly handles the most complex, edge-case scoring rules of Yahtzee functionally:

*   **Handling Ties:** The functional state comparison correctly calculates the difference between round states to announce round winners, grouping tied players dynamically.
*   **Yahtzee Bonus System:** The system strictly follows the rule of awarding 100 points for extra Yahtzees immutably.
*   **Upper Bonus Math:** The system correctly evaluates the Upper Section limit, triggering the 35-point addition dynamically if a player's upper section score is $\ge 63$.