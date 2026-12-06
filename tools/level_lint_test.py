#!/usr/bin/env python3
"""level_lint için yalnız standart kütüphane kullanan sentetik testler."""

import unittest
from dataclasses import replace
from pathlib import Path
import subprocess
import contextlib
import io
import math
import sys
import types
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from tools import level_lint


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
    capsule_height=1.9,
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
TEST_METRICS = {"visual_height": 3.0, "collider_height": 1.9,
                "view_width": 30.0, "view_height": 16.875}


def lint_design(text):
    return level_lint.lint_text(text, BASE_TUNING, metrics=TEST_METRICS)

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
    # Dots retain empty top rows because the parser skips initial whitespace-only lines.
    cells = [["." for _ in range(width)] for _ in range(height)]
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


def design_map(width=18, height=10, left_end=3, right_start=11, roof=None, anchor=None):
    # Dots retain empty top rows because the parser skips initial whitespace-only lines.
    cells = [["." for _ in range(width)] for _ in range(height)]
    for x in range(left_end + 1):
        cells[0][x] = "#"
    for x in range(right_start, width):
        cells[0][x] = "#"
    cells[1][1] = "S"
    if roof:
        for x, y, tile in roof:
            cells[y][x] = tile
    if anchor:
        x, y, tile = anchor
        cells[y][x] = tile
    return "\n".join("".join(row) for row in reversed(cells))


class LevelLintTests(unittest.TestCase):
    def test_v07_metrics_use_three_tile_visual_and_1_9_tile_collider(self):
        metrics = level_lint._read_studio_metrics(Path(__file__).resolve().parents[1])
        self.assertEqual(metrics["visual_height"], 3.0)
        self.assertEqual(TEST_METRICS["collider_height"], 1.9)
        self.assertEqual(TEST_METRICS["collider_height"] + level_lint.PLAYER_CLEARANCE, 3.0)
        self.assertEqual(level_lint.MIN_CEILING_WARNING_CLEARANCE, 1.0)

    def test_min_ceiling_error_warning_and_clearance(self):
        cramped = design_map(left_end=7, right_start=9, roof=[(3, 3, "X")])
        error = lint_design(cramped)
        self.assertIn("MIN_CEILING", issue_codes(error, "error"))
        warning = lint_design(design_map(left_end=7, right_start=9, roof=[(3, 4, "X")]))
        self.assertIn("MIN_CEILING", issue_codes(warning, "warning"))
        clear = lint_design(design_map(left_end=7, right_start=9))
        self.assertNotIn("MIN_CEILING", issue_codes(clear))

    def test_breakable_wall_above_head_counts_as_ceiling(self):
        result = lint_design(
            design_map(left_end=7, right_start=9, roof=[(3, 3, "W")]))
        self.assertIn("MIN_CEILING", issue_codes(result, "error"))

    def test_breakable_wall_column_overlapping_player_does_not_fake_ceiling(self):
        width, height = 7, 10
        cells = [["." for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        cells[0][3] = "W"
        for y in range(1, 5):
            cells[y][3] = "W"
        cells[1][3] = "S"
        result = lint_design("\n".join("".join(row) for row in reversed(cells)))
        self.assertNotIn("MIN_CEILING", issue_codes(result))

    def test_gap_class_jump_hook_and_unlandable_gap(self):
        jumping = lint_design(design_map(right_start=8))
        self.assertTrue(any(gap["classification"] == "zıplama" for gap in jumping.gaps))
        hook = lint_design(design_map(anchor=(7, 5, "#")))
        self.assertTrue(any(gap["classification"] == "kanca gerekir" for gap in hook.gaps))
        blocked_landing = lint_design(
            design_map(right_start=16, roof=[(16, 1, "X"), (16, 2, "X"),
                                              (17, 1, "X"), (17, 2, "X"),
                                              (16, 3, "^"), (17, 3, "^")]))
        self.assertIn("GAP_CLASS", issue_codes(blocked_landing, "error"))

    def test_spawn_framing_warns_on_dense_camera_and_passes_sparse_camera(self):
        width, height = 40, 22
        cells = [["#" for _ in range(width)] for _ in range(height)]
        cells[1][20] = "S"
        cells[1][2] = " "
        dense = "\n".join("".join(row) for row in reversed(cells))
        self.assertIn("SPAWN_FRAMING", issue_codes(
            lint_design(dense), "warning"))
        sparse = lint_design(make_level())
        self.assertNotIn("SPAWN_FRAMING", issue_codes(sparse))

    def test_sign_overlap_warns_near_spawn_and_passes_far_sign(self):
        near = set_cell(make_level(sign=True), 14, 1, "1")
        far = make_level(sign=True)
        self.assertIn("SIGN_OVERLAP", issue_codes(
            lint_design(near), "warning"))
        self.assertNotIn("SIGN_OVERLAP", issue_codes(
            lint_design(far)))

    def test_hook_target_visible_accepts_visible_anchor_and_rejects_occluded(self):
        visible = lint_design(design_map(anchor=(7, 5, "#")))
        self.assertNotIn("HOOK_TARGET_VISIBLE", issue_codes(visible, "error"))
        occluded = lint_design(
            design_map(anchor=(7, 5, "#"),
                       roof=[(5, 1, "X"), (5, 2, "X"), (5, 3, "X"),
                             (5, 4, "X"), (5, 5, "X")]))
        self.assertIn("HOOK_TARGET_VISIBLE", issue_codes(occluded, "error"))

    def test_hook_flight_can_reverse_input_to_reach_short_landing(self):
        # Denetçi vakasının x koordinatları 160 azaltılarak küçük fixture'a taşındı:
        # kanca (177,9) -> (17,9), iniş (181,4) -> (21,4).
        width, height = 26, 18
        cells = [["." for _ in range(width)] for _ in range(height)]
        for x in range(5, 15):
            cells[3][x] = "#"
        for x in range(20, 25):
            cells[3][x] = "#"
        cells[9][17] = "#"
        data = level_lint.parse_map(
            "\n".join("".join(row) for row in reversed(cells)))
        source, anchor, target = (9, 4), (17, 9), (21, 4)
        target_point = (anchor[0] + 0.5, anchor[1] + 0.5)
        fixed_input, _ = level_lint._simulate_grapple(
            data, source, anchor, target_point, BASE_TUNING)
        responsive_input, _ = level_lint._simulate_grapple(
            data, source, anchor, target_point, BASE_TUNING, responsive_air_control=True)
        self.assertNotIn(target, fixed_input)
        self.assertIn(target, responsive_input)

    def test_jump_then_air_hook_reaches_platform_outside_ground_hook_range(self):
        width, height = 22, 14
        cells = [["." for _ in range(width)] for _ in range(height)]
        for x in range(0, 3):
            cells[0][x] = "#"
        for x in range(16, 22):
            cells[0][x] = "#"
        anchor = (10, 8)
        cells[anchor[1]][anchor[0]] = "#"
        cells[anchor[1] + 1][anchor[0]] = "^"
        source, target = (1, 1), (16, 1)
        cells[source[1]][source[0]] = "S"
        cells[target[1]][target[0]] = "E"
        tuning = BASE_TUNING
        data = level_lint.parse_map(
            "\n".join("".join(row) for row in reversed(cells)))
        ground_hand = (source[0] + 1.0, source[1] + tuning.capsule_height / 2.0)
        anchor_point = (anchor[0] + 0.5, anchor[1] + 0.5)
        self.assertGreater(math.dist(ground_hand, anchor_point), tuning.hook_range)
        self.assertNotIn(target, {edge.destination for edge in
                                  level_lint._make_graph(data, tuning)[0][source]})
        profile_graph, _ = level_lint._make_graph(data, tuning, profile_mode=True)
        self.assertIn(target, {edge.destination for edge in profile_graph[source]})
        text = "\n".join("".join(row) for row in reversed(cells))
        quick = level_lint.lint_text(text, tuning, metrics=TEST_METRICS)
        self.assertNotIn(target, quick.reachable)
        self.assertFalse(quick.deep_mode)
        deep = level_lint.lint_text(text, tuning, metrics=TEST_METRICS,
                                    deep_mode=True)
        self.assertIn(target, deep.reachable)
        self.assertTrue(deep.deep_mode)

    def test_default_profile_reads_legacy_movement_asset(self):
        repo = Path(__file__).resolve().parents[1]
        default = level_lint.read_tuning(repo)
        explicit = level_lint.read_tuning(
            repo, movement_path=repo / "Assets/_Project/Data/Tuning/PlayerMovementTuning.asset")
        self.assertEqual(default, explicit)
        self.assertEqual(8.0, default.effective_hook_range)

    def test_default_cli_is_byte_identical_to_448d8be_on_level01(self):
        repo = Path(__file__).resolve().parents[1]
        source = subprocess.run(
            ["git", "show", "448d8be:tools/level_lint.py"], cwd=repo,
            check=True, capture_output=True, text=True).stdout
        name = "_legacy_level_lint_448d8be"
        legacy = types.ModuleType(name)
        legacy.__file__ = str(repo / "tools" / "level_lint.py")
        sys.modules[name] = legacy
        try:
            exec(compile(source, legacy.__file__, "exec"), legacy.__dict__)
            level = repo / "Assets/_Project/Data/Levels/Level_01.txt"
            args = [str(level), "--repo", str(repo)]
            tuning = level_lint.read_tuning(repo)
            result = level_lint.lint_text(level.read_text(encoding="utf-8"), tuning)
            legacy_result = legacy.LintResult(
                result.map_data, result.tuning,
                [legacy.Issue(issue.severity, issue.message, issue.line,
                              issue.column, issue.code) for issue in result.issues],
                reachable=result.reachable, path=result.path,
                first_unreachable=result.first_unreachable,
                farthest_reached=result.farthest_reached,
                jump_peak=result.jump_peak, exit_reachable=result.exit_reachable)
            with mock.patch.object(legacy, "lint_text", return_value=legacy_result), \
                    mock.patch.object(level_lint, "lint_text", return_value=result):
                for output_options in ([], ["--json"]):
                    with self.subTest(output_options=output_options):
                        old_output = io.StringIO()
                        with contextlib.redirect_stdout(old_output):
                            old_code = legacy.main([*args, *output_options])
                        new_output = io.StringIO()
                        with contextlib.redirect_stdout(new_output):
                            new_code = level_lint.main([*args, *output_options])
                        self.assertEqual(old_output.getvalue(), new_output.getvalue())
                        self.assertEqual(old_code, new_code)
        finally:
            sys.modules.pop(name, None)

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
        width, height = 9, 12
        cells = [[" " for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        for y in range(1, 11):
            cells[y][3] = "#"
            cells[y][5] = "#"
        cells[1][4] = "S"
        data = level_lint.parse_map(
            "\n".join("".join(row) for row in reversed(cells)))
        self.assertTrue(level_lint._can_wall_climb(data, (4, 1), 9, BASE_TUNING))
        cells[5][5] = " "
        single_wall = level_lint.parse_map(
            "\n".join("".join(row) for row in reversed(cells)))
        self.assertFalse(level_lint._can_wall_climb(
            single_wall, (4, 1), 9, BASE_TUNING))

    def test_single_wall_climb_edge_is_blocked_by_overhead_collision(self):
        width, height = 10, 12
        cells = [["." for _ in range(width)] for _ in range(height)]
        for x in range(width):
            cells[0][x] = "#"
        for y in range(1, 8):
            cells[y][5] = "#"
        for x in range(2, 8):
            cells[7][x] = "#"
        cells[1][4] = "S"
        cells[5][4] = "X"
        data = level_lint.parse_map(
            "\n".join("".join(row) for row in reversed(cells)))
        tuning = replace(BASE_TUNING, wall_jump_h_speed=16.25)
        graph, _ = level_lint._make_graph(data, tuning)
        self.assertEqual(height, data.height)
        self.assertTrue(level_lint.is_standable(data, 4, 8, tuning))
        self.assertFalse(level_lint._clear_segment(
            data, (4.5, 1.0), (4.5, 8.0), tuning)[0])
        self.assertNotIn((4, 8), {edge.destination for edge in graph[(4, 1)]})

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
        self.assertGreater(tuning.wall_jump_h_speed, 0.0)
        self.assertTrue(result.exit_reachable,
                        "HEAD Level_01 oyunda doğrulanmış; erişim grafiği E'ye ulaşmalı. "
                        f"İlk ulaşılamayan={result.first_unreachable}, en uzak={result.farthest_reached}")


if __name__ == "__main__":
    unittest.main(verbosity=2)
