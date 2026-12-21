# Learnings

- **Rule:** Namespaces must not share a name with any project or Godot type; use `Combos` and `Inputs`. **Why:** Name resolution otherwise hides types used by the game. **Found:** Step 2.
- **Rule:** InputMap events use `device = -1` and `physical_keycode`; verify codes against Godot's `Key` enum (`Tab = 4194306`, not Backspace `4194308`). **Why:** Incorrect event fields or key codes bind the wrong physical input. **Found:** Step 1.
- **Rule:** A top-down camera uses a negative X pitch (`rotation_degrees.x = -55`) and should have `global_position.y > 0`. **Why:** A positive pitch points the camera away from the intended arena view. **Found:** Step 1.
- **Rule:** A matcher or state machine must preserve the strongest result produced during one frame. **Why:** Later weaker transitions must not hide a phase completion, failure, or completion. **Found:** Step 2.
- **Rule:** Filter `InputEventKey.Echo` before processing key input. **Why:** Repeated key-down events can fail an active Hold and corrupt input grouping. **Found:** Step 3.
- **Rule:** Check for the headless display server before calling keyboard-layout APIs. **Why:** `KeyboardGetLabelFromPhysical` is unsupported there and logs real errors. **Found:** Step 3.
- **Rule:** Anchor simulated-input probe timing to event receipt, not the `ParseInputEvent` call. **Why:** Graphical input dispatch can be deferred until the next frame. **Found:** Step 3.
- **Rule:** In headless runs, `ERROR: Parameter "m" is null ... mesh_get_surface_count` comes from the dummy renderer and is harmless; treat every other `ERROR` as real. **Why:** The dummy renderer reports this known limitation even when scene loading succeeds. **Found:** Step 1.