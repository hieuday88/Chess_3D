# Chess 3D (Unity)

A 3D chess project built with Unity, featuring playable modes for humans and AI, a hybrid chess engine pipeline, and tools for strength benchmarking.

## Features

- Human vs Human mode
- Human vs AI mode
- AI vs AI mode
- Legal move validation with check, checkmate, and stalemate detection
- Castling support adapted to the current 3D board setup
- Hybrid AI pipeline:
	- Opening book
	- Endgame tablebase
	- Online Stockfish
	- Minimax fallback
- Elo-oriented AI scaling
- Gauntlet benchmarking and Elo estimation
- Multi-endpoint Stockfish failover with endpoint health tracking

## Project Structure

Key scripts:

- Assets/_Scripts/GameManager.cs
	- Controls gameplay flow and AI turns
	- Handles Stockfish endpoint failover in runtime play

- Assets/_Scripts/Core/GameState.cs
	- Owns board state and move execution
	- Updates castling rights, en passant target, and move history

- Assets/_Scripts/Core/RulesEngine.cs
	- Core chess legality rules
	- Check/checkmate/stalemate logic
	- Castling move generation and validation

- Assets/_Scripts/AI/OnlineStockfishService.cs
	- Calls online Stockfish endpoints
	- Handles endpoint-specific request style and response parsing

- Assets/_Scripts/AI/AIGauntlet.cs
	- Runs Hybrid vs Legacy AI benchmark matches
	- Reports win/loss/draw stats and estimated Elo

- Assets/_Scripts/Board.cs
	- Initializes and renders 3D board pieces
	- Handles visual piece movement and castling rook animation

## Getting Started

Requirements:

- A compatible Unity Editor version for this project

How to run:

1. Open Unity Hub.
2. Add and open this project folder.
3. Open a scene from Assets/Scenes.
4. Press Play in the Editor.

Tip:

- Check ProjectSettings/ProjectVersion.txt if you need the exact Unity version.

## Basic Gameplay

- Click a piece to select it.
- Legal destinations are highlighted.
- Click a highlighted tile to execute the move.
- Rules are validated before execution.

## Canvas HUD (Scene-Based)

This project now supports a scene-based Canvas HUD via:

- Assets/_Scripts/UI/GameHUDCanvasController.cs

Recommended setup in your scene:

1. Create a Canvas (Screen Space - Overlay).
2. Create a root panel for the HUD.
3. Add UI elements:
	- Buttons: Reset, PvP, PvE, AI vs AI, AI White, AI Black, Collapse
	- Slider: Elo
	- Text labels: Turn, Phase, Mode, AI Side, Difficulty, Status, Think Time, Elo Value
4. Add GameHUDCanvasController to a HUD GameObject.
5. Assign all UI references in the inspector.

Compatibility behavior:

- If a GameHUDCanvasController exists in the scene, legacy IMGUI HUD is skipped.
- If neither Canvas HUD nor legacy HUD exists, GameManager auto-creates the legacy HUD as fallback.

## AI Configuration and Elo

The AI strength is controlled by an Elo range in GameManager (600 to 3000).

As Elo changes, the system scales Stockfish parameters such as:

- Search depth
- Move time in milliseconds
- Request timeout in milliseconds

Notes:

- For stockfish.online, depth is automatically clamped to meet endpoint limits.

## Online Stockfish Failover

The project supports two Stockfish endpoints:

- Primary endpoint
- Backup endpoint

Failover behavior:

1. Try the preferred endpoint first.
2. If it fails, try the other endpoint.
3. Mark failed endpoints as temporarily unhealthy.
4. Skip unhealthy endpoints until cooldown expires.
5. Log endpoint failure reason and retry timing.

Typical runtime logs include:

- Which endpoint failed
- Error reason
- retryAfterMs
- Endpoint skipped due to unhealthy state

## AIGauntlet (Benchmark and Elo Estimation)

AIGauntlet compares Hybrid AI against Legacy AI over multiple games.

Reported metrics include:

- Games played
- Win/Loss/Draw counts
- Hybrid and legacy scores
- Average think time
- Stockfish success and failure breakdown
- Elo delta and estimated hybrid Elo

Run options in the component inspector:

- Run AI Gauntlet
- Run Elo Calibration Sweep

## Castling in 3D Custom Setups

Castling logic is adapted to the current king setup on the back rank.
It is not hardcoded to a single 2D classical file assumption, so it works with your 3D arrangement as long as castling conditions are satisfied.

## Troubleshooting

### 404 Cannot GET

Usually indicates wrong method or path for an endpoint. Verify endpoint URL and request style.

### Missing parameter

The endpoint expects parameters that are missing or differently named. Verify fen, depth, movetime, and endpoint-specific format.

### 429 Too Many Requests / Access denied

You are being rate-limited or blocked by provider protection. Reduce call frequency, increase cooldowns, or use a local Stockfish engine.

### Depth limit errors

Some endpoints enforce max depth. Keep depth within provider constraints.

## Suggested Next Improvements

- Add local Stockfish (UCI) integration for quota-free analysis
- Increase gauntlet game count (for example 100 to 200) for more stable Elo estimates
- Fine-tune Elo-to-Stockfish parameter mapping from calibration results

## License

This project is licensed under the MIT License.
See LICENSE for details.
