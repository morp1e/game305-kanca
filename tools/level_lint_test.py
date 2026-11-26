#!/usr/bin/env python3
"""level_lint için yalnız standart kütüphane kullanan sentetik testler."""

import unittest
from dataclasses import replace
from pathlib import Path
import subprocess

import level_lint


BASE_TUNING = level_lint.Tuning(
    gravity=112.5,
    jump_speed=13.125,
    max_run_speed=11.25,
    var_jump_time=0.2,
    half_gravity_threshold=5.0,
    max_fall_speed=20.0,
    fast_max_fall_speed=30.0,
    fast_max_accel=37.5,
    run_accel=125.0,
    run_reduce=50.0,
    air_multiplier=0.65,
    jump_h_boost=5.0,
    launch_jump_bonus=2.0,
    wall_jump_enabled=True,
    wall_jump_h_speed=1.0,
    wall_jump_force_time=0.16,
    wall_slide_time=0.8,
    wall_jump_check_dist=0.375,
    capsule_width=0.8,
    capsule_height=1.8,
    fixed_delta_time=0.02,
    hook_range=8.0,
    pull_speed=30.0,
    max_pull_time=0.6,
    arrive_distance=0.5,
    pull_curve_min=1.0,
    exit_speed_mult=0.667,
    exit_up_mult=0.75,
    keep_faster_incoming_speed=True,
    post_launch_jump_window=0.1,
)

EXPECTED_HEAD_ARENA = (
    "............................",
    "............................",
    "............................",
    "............................",
    "............................",
    "............................",
    "............................",
    "............................",
    "............................",
    "............................",
    "............................",
    "..............B.............",
)


def make_level(width=38, start_x=15, checkpoint_x=18, boss_x=20, exit_x=25,
               sign=False):
    height = 15
    cells = [[" " for _ in range(width)] for _ in range(height)]
    for x in range(width):
        cells[0][x] = "#"

    arena_left = boss_x - 14
    for x in range(arena_left, arena_left + 28):
        cells[13][x] = "#"
    for y in range(4, 13):
        cells[y][arena_left - 2] = "#"
        cells[y][arena_left - 1] = "#"
        cells[y][arena_left + 28] = "#"
        cells[y][arena_left + 29] = "#"

    cells[1][start_x] = "S"
    if checkpoint_x is not None:
        checkpoint_positions = checkpoint_x if isinstance(checkpoint_x, (list, tuple)) else [checkpoint_x]
        for position in checkpoint_positions:
            cells[1][position] = "C"
    cells[1][boss_x] = "B"
    cells[1][exit_x] = "E"
    if sign:
        cells[1][4] = "1"

    text = "@name Synthetic\n@theme cave\n"
    if sign:
        text += "@sign 1 North gate\n"
    text += "\n".join("".join(row) for row in reversed(cells))
    return text


def map_row_indices(text):
    lines = text.splitlines()
    indices = []
    content_started = False
    for index, line in enumerate(lines):
        if line.startswith(";"):
            continue
        if not content_started and (not line.strip() or line.startswith("@")):
            continue
        content_started = True
        indices.append(index)
    return lines, indices


def set_cell(text, x, y, character):
    lines, indices = map_row_indices(text)
    row_index = indices[len(indices) - 1 - y]
    row = list(lines[row_index])
    row[x] = character
    lines[row_index] = "".join(row)
    return "\n".join(lines)


def replace_map_marker(text, old, new):
    lines, indices = map_row_indices(text)
    for row_index in indices:
        if old in lines[row_index]:
            lines[row_index] = lines[row_index].replace(old, new, 1)
            return "\n".join(lines)
    return text


def issue_codes(result, severity=None):
    issues = result.issues if severity is None else [
        issue for issue in result.issues if issue.severity == severity]
    return {issue.code for issue in issues}


class LevelLintTests(unittest.TestCase):
    def test_head_boss_pattern_is_fixed_28_by_12_reference(self):
        self.assertEqual(EXPECTED_HEAD_ARENA, level_lint.BOSS_ARENA_PATTERN)
        self.assertEqual(12, len(EXPECTED_HEAD_ARENA))
        self.assertTrue(all(len(row) == 28 for row in EXPECTED_HEAD_ARENA))
        self.assertEqual("B", EXPECTED_HEAD_ARENA[-1][14])

    def test_valid_map_headers_sign_and_path_pass(self):
        result = level_lint.lint_text(make_level(sign=True), BASE_TUNING)
        self.assertTrue(result.exit_reachable)
        self.assertNotIn("start-count", issue_codes(result, "error"))
        self.assertNotIn("boss-arena-pattern", issue_codes(result, "error"))
        self.assertNotIn("unknown-character", issue_codes(result, "error"))
        self.assertNotIn("missing-sign", issue_codes(result, "warning"))

    def test_start_must_be_unique(self):
        missing = level_lint.lint_text(replace_map_marker(make_level(), "S", " "), BASE_TUNING)
        duplicate = level_lint.lint_text(replace_map_marker(make_level(), "S", "SS"), BASE_TUNING)
        self.assertIn("start-count", issue_codes(missing, "error"))
        self.assertIn("start-count", issue_codes(duplicate, "error"))

    def test_boss_and_exit_are_required(self):
        no_boss = level_lint.lint_text(replace_map_marker(make_level(), "B", " "), BASE_TUNING)
        no_exit = level_lint.lint_text(replace_map_marker(make_level(), "E", " "), BASE_TUNING)
        self.assertIn("boss-missing", issue_codes(no_boss, "error"))
        self.assertIn("exit-missing", issue_codes(no_exit, "error"))

    def test_unknown_character_is_error_with_source_position(self):
        text = replace_map_marker(make_level(), "S", "?")
        data = level_lint.parse_map(text)
        unknown = next(issue for issue in data.issues if issue.code == "unknown-character")
        self.assertEqual("error", unknown.severity)
        self.assertGreater(unknown.line, 0)
        self.assertGreater(unknown.column, 0)

    def test_new_characters_and_headers_parse(self):
        text = "@name Demo\n@theme forest\n@sign 3 Look up\n" \
               "  L3W%\nS####\n#####"
        data = level_lint.parse_map(text)
        self.assertEqual("forest", data.headers["theme"])
        self.assertEqual([("3", 3)], data.signs)
        self.assertFalse(data.issues)
        self.assertEqual("S", data.cell(0, 1))

    def test_comments_headers_row_order_and_ragged_rows_match_parser_rules(self):
        data = level_lint.parse_map("; first\n\n@name Short\n@theme moss\nS#\n#\n")
        self.assertEqual(2, data.height)
        self.assertEqual(2, data.width)
        self.assertEqual("S", data.cell(0, 1))
        self.assertEqual("#", data.cell(0, 0))
        self.assertEqual(" ", data.cell(1, 0))
        self.assertEqual("moss", data.headers["theme"])

    def test_sign_mismatch_is_warning(self):
        missing = level_lint.lint_text(make_level(sign=True).replace("@sign 1 North gate\n", ""), BASE_TUNING)
        extra = level_lint.lint_text(make_level().replace("@theme cave\n", "@theme cave\n@sign 2 Not used\n"),
                                     BASE_TUNING)
        self.assertIn("missing-sign", issue_codes(missing, "warning"))
        self.assertIn("unused-sign", issue_codes(extra, "warning"))

    def test_player_needs_two_clear_tiles_and_floor(self):
        text = make_level()
        # S üstündeki ikinci hücreyi katı yap.
        clearance = level_lint.lint_text(set_cell(text, 15, 2, "#"), BASE_TUNING)
        self.assertIn("start-clearance", issue_codes(clearance, "error"))

        no_floor = set_cell(text, 15, 0, " ")
        floor_result = level_lint.lint_text(no_floor, BASE_TUNING)
        self.assertIn("start-floor", issue_codes(floor_result, "error"))

    def test_checkpoint_horizontal_gap_limit_is_parameterized(self):
        text = make_level(width=125, start_x=2, checkpoint_x=[70, 90], boss_x=100, exit_x=120)
        result = level_lint.lint_text(text, BASE_TUNING, checkpoint_max_distance=60)
        self.assertIn("checkpoint-gap", issue_codes(result, "error"))
        within = level_lint.lint_text(make_level(), BASE_TUNING, checkpoint_max_distance=60)
        self.assertNotIn("checkpoint-gap", issue_codes(within, "error"))

    def test_checkpoint_and_grounded_enemy_airborne_warnings(self):
        text = make_level()
        text = set_cell(text, 12, 3, "w")
        text = set_cell(text, 13, 5, "f")
        result = level_lint.lint_text(text, BASE_TUNING)
        self.assertIn("missing-ground", issue_codes(result, "warning"))
        warnings = [issue.message for issue in result.warnings]
        self.assertFalse(any("Düşman f altında" in warning for warning in warnings))

    def test_arena_pattern_floor_ceiling_and_side_walls(self):
        valid = level_lint.lint_text(make_level(), BASE_TUNING)
        self.assertNotIn("boss-arena-pattern", issue_codes(valid, "error"))
        for broken in (
            set_cell(make_level(), 4, 4, "."),
            set_cell(make_level(), 6, 0, "."),
            set_cell(make_level(), 6, 13, "."),
        ):
            invalid = level_lint.lint_text(broken, BASE_TUNING)
            self.assertIn("boss-arena-pattern", issue_codes(invalid, "error"))

    def test_four_tile_wall_is_not_climbable_with_one_speed_and_no_opposite_wall(self):
        width, height = 14, 8
        cells = [[" " for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        for y in range(1, 5):
            cells[y][5] = "X"
        cells[1][2] = "S"
        cells[1][10] = "E"
        text = "\n".join("".join(row) for row in reversed(cells))
        result = level_lint.lint_text(text, BASE_TUNING)
        self.assertFalse(result.exit_reachable)
        self.assertIn("exit-unreachable", issue_codes(result, "error"))

    def test_wall_jump_can_climb_only_with_opposing_wall_for_low_speed(self):
        width, height = 9, 10
        cells = [[" " for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        for y in range(1, 9):
            cells[y][3] = "#"
            cells[y][5] = "#"
        cells[6][4] = "#"
        cells[1][4] = "S"
        cells[7][4] = "E"
        text = "\n".join("".join(row) for row in reversed(cells))
        result = level_lint.lint_text(text, BASE_TUNING)
        self.assertTrue(result.exit_reachable)

    def test_hook_cannot_attach_to_x_and_x_does_not_bridge_gap(self):
        width, height = 21, 9
        cells = [[" " for _ in range(width)] for _ in range(height)]
        for x in list(range(0, 5)) + list(range(16, 21)):
            cells[0][x] = "#"
        cells[1][3] = "S"
        cells[3][10] = "X"
        cells[1][18] = "E"
        text = "\n".join("".join(row) for row in reversed(cells))
        result = level_lint.lint_text(text, BASE_TUNING)
        self.assertNotIn("X", level_lint.HOOKABLE)
        self.assertFalse(result.exit_reachable)

    def test_hook_line_of_sight_rejects_intervening_wall(self):
        data = level_lint.parse_map("   # #\n      \nS#####")
        self.assertFalse(level_lint.hook_line_of_sight(data, (1.5, 1.8), (5, 2)))
        self.assertTrue(level_lint.hook_line_of_sight(data, (1.5, 1.8), (2, 2)))

    def test_spike_cell_is_not_a_landing_cell(self):
        data = level_lint.parse_map("  ^  \n#####")
        self.assertFalse(level_lint.is_standable(data, 2, 1, BASE_TUNING))
        self.assertTrue(level_lint.is_standable(data, 1, 1, BASE_TUNING))

    def test_walk_off_then_fall_reaches_lower_platform(self):
        width, height = 8, 7
        cells = [[" " for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        for x in range(3):
            cells[2][x] = "#"
        cells[3][1] = "S"
        cells[1][4] = "E"
        text = "\n".join("".join(row) for row in reversed(cells))
        result = level_lint.lint_text(text, BASE_TUNING)
        self.assertTrue(result.exit_reachable)

    def test_required_breakable_wall_is_warned(self):
        width, height = 8, 7
        cells = [[" " for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        for y in range(1, 5):
            cells[y][3] = "W"
        cells[1][1] = "S"
        cells[1][6] = "E"
        text = "\n".join("".join(row) for row in reversed(cells))
        result = level_lint.lint_text(text, BASE_TUNING)
        self.assertTrue(result.exit_reachable)
        self.assertIn("required-breakable-wall", issue_codes(result, "warning"))

    def test_access_result_reports_first_unreachable_and_farthest(self):
        width, height = 10, 9
        cells = [[" " for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        for y in range(1, height):
            cells[y][4] = "X"
        cells[1][1] = "S"
        cells[1][8] = "E"
        text = "\n".join("".join(row) for row in reversed(cells))
        result = level_lint.lint_text(text, BASE_TUNING)
        self.assertFalse(result.exit_reachable)
        self.assertIn("exit-unreachable", issue_codes(result, "error"))
        self.assertIn("unreachable-region", issue_codes(result, "warning"))
        self.assertIsNotNone(result.farthest_reached)

    def test_jump_height_matches_full_hold_tuning(self):
        peak, _ = level_lint._simulate_jump(BASE_TUNING)
        self.assertAlmostEqual(3.6, peak, places=5)
        self.assertEqual(3, int(peak))

    def test_worktree_wall_jump_tuning_changes_climb_gate(self):
        normal = replace(BASE_TUNING, wall_jump_h_speed=16.25)
        node = (2, 1)
        width, height = 6, 9
        cells = [[" " for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        for y in range(1, 9):
            cells[y][3] = "#"
        data = level_lint.parse_map("\n".join("".join(row) for row in reversed(cells)))
        self.assertFalse(level_lint._can_wall_climb(data, node, 7, BASE_TUNING))
        self.assertTrue(level_lint._can_wall_climb(data, node, 7, normal))

    def test_head_level01_calibrates_as_reachable_with_worktree_tuning(self):
        repo = Path(__file__).resolve().parents[1]
        head_map = subprocess.run(
            ["git", "show", "HEAD:Assets/_Project/Data/Levels/Level_01.txt"],
            cwd=repo, check=True, capture_output=True, text=True).stdout
        tuning = level_lint.read_tuning(repo)
        result = level_lint.lint_text(head_map, tuning)
        self.assertEqual(16.25, tuning.wall_jump_h_speed)
        self.assertTrue(result.exit_reachable,
                        "HEAD Level_01 oyunda doğrulanmış; erişim grafiği E'ye ulaşmalı. "
                        f"İlk ulaşılamayan={result.first_unreachable}, en uzak={result.farthest_reached}")


if __name__ == "__main__":
    unittest.main(verbosity=2)
