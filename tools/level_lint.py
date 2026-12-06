#!/usr/bin/env python3
"""Metin bölüm haritaları için yapısal ve yaklaşık erişim denetimi."""

from __future__ import annotations

import argparse
import json
import math
import re
import sys
from collections import defaultdict, deque
from dataclasses import asdict, dataclass, field
from pathlib import Path
from typing import Iterable


SOLID = frozenset("#X%W")
HOOKABLE = frozenset("#%W")
ENEMIES = frozenset("wtb")
ALLOWED = frozenset("#X~^SCzwftbkdBE.%W123456789L")
EMPTY = frozenset(" .")
EPSILON = 1e-9
EMPTY_CELLS = frozenset()

# Studio ölçü standardı ve linter eşikleri. En düşük geçiş collider (1.9 karo)
# + 1.1 karo ek açıklık; 1 karo ek tasarım payıyla 4 karo uyarı sınırıdır. Görüş alanı
# sanat standardından gelir. Katı karo oranı >%40 ve işaret yakınlığı <2 karo
# kompozisyon/öğretim okunabilirliği eşikleridir.
PLAYER_VISUAL_HEIGHT = 3.0
PLAYER_CLEARANCE = 1.1
MIN_CEILING_WARNING_CLEARANCE = 1.0
VIEW_WIDTH = 30.0
VIEW_HEIGHT = 16.875
SPAWN_SOLID_RATIO_WARNING = 0.40
SIGN_SPAWN_DISTANCE_WARNING = 2.0
JUMP_RANGE_SAFETY = 0.85
DYNAMIC_INPUT_INTERVAL = 0.1
DYNAMIC_MAX_STATES = 64
AIR_HOOK_TARGET_BUDGET = 1
AIR_HOOK_STATE_BUDGET = 3

# Git HEAD Level_01.txt boss alanı: üstten alta doğru, B hücresi alt satırın
# 15. sütununda. Taban ve tavan bu 12x28 iç desenin hemen dışındadır.
BOSS_ARENA_PATTERN = (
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
BOSS_ARENA_WIDTH = 28
BOSS_ARENA_HEIGHT = 12
BOSS_COLUMN = 15
BOSS_SIDE_WALL_THICKNESS = 2
BOSS_SIDE_WALL_START_OFFSET = 3


@dataclass(frozen=True)
class Issue:
    severity: str
    message: str
    line: int
    column: int
    code: str
    region: str = ""


@dataclass
class MapData:
    rows: list[str] = field(default_factory=list)
    source_lines: list[int] = field(default_factory=list)
    headers: dict[str, str] = field(default_factory=dict)
    signs: list[tuple[str, int]] = field(default_factory=list)
    issues: list[Issue] = field(default_factory=list)
    width: int = 0
    _height: int = 0
    solid_rows: list[int] = field(default_factory=list)
    hazard_rows: list[int] = field(default_factory=list)
    anchor_buckets: dict[tuple[int, int], list[tuple[int, int]]] = field(default_factory=dict)
    los_cache: dict[tuple[tuple[float, float], tuple[int, int]], bool] = field(default_factory=dict)

    @property
    def height(self) -> int:
        return self._height

    def cell(self, x: int, y: int) -> str:
        height = self._height
        if x < 0 or y < 0 or y >= height:
            return " "
        row = self.rows[height - 1 - y]
        return row[x] if x < len(row) else " "

    def position(self, x: int, y: int) -> tuple[int, int]:
        if not self.source_lines:
            return 1, max(1, x + 1)
        row_index = min(max(self.height - 1 - y, 0), self.height - 1)
        return self.source_lines[row_index], max(1, x + 1)

    def positions(self, character: str) -> list[tuple[int, int]]:
        found = []
        for y in range(self.height):
            for x in range(self.width):
                if self.cell(x, y) == character:
                    found.append((x, y))
        return found


@dataclass(frozen=True)
class Tuning:
    gravity: float
    jump_speed: float
    max_run_speed: float
    var_jump_time: float
    half_gravity_threshold: float
    max_fall_speed: float
    fast_max_fall_speed: float
    fast_max_accel: float
    run_accel: float
    run_reduce: float
    air_multiplier: float
    jump_h_boost: float
    launch_jump_bonus: float
    wall_jump_enabled: bool
    wall_jump_h_speed: float
    wall_jump_force_time: float
    wall_slide_time: float
    wall_jump_check_dist: float
    capsule_width: float
    capsule_height: float
    fixed_delta_time: float
    hook_range: float
    pull_speed: float
    max_pull_time: float
    arrive_distance: float
    pull_curve_min: float
    exit_speed_mult: float
    exit_up_mult: float
    keep_faster_incoming_speed: bool
    post_launch_jump_window: float
    fall_gravity_mult: float = 1.0
    over_speed_decel: float = 20.0
    hook_cooldown: float = 0.2

    @property
    def effective_hook_range(self) -> float:
        return max(0.0, min(self.hook_range,
                            self.pull_speed * self.max_pull_time * self.pull_curve_min))


@dataclass(frozen=True)
class Edge:
    destination: tuple[int, int]
    breakables: frozenset[tuple[int, int]] = frozenset()


@dataclass
class LintResult:
    map_data: MapData
    tuning: Tuning
    issues: list[Issue]
    reachable: set[tuple[int, int]] = field(default_factory=set)
    path: list[tuple[int, int]] = field(default_factory=list)
    first_unreachable: tuple[int, int] | None = None
    farthest_reached: tuple[int, int] | None = None
    jump_peak: float = 0.0
    exit_reachable: bool = False
    gaps: list[dict] = field(default_factory=list)
    profile_name: str = "default"
    metrics: dict[str, float] = field(default_factory=dict)
    deep_mode: bool = False

    @property
    def errors(self) -> list[Issue]:
        return [issue for issue in self.issues if issue.severity == "error"]

    @property
    def warnings(self) -> list[Issue]:
        return [issue for issue in self.issues if issue.severity == "warning"]


def parse_map(text: str) -> MapData:
    """LevelMapParser kurallarını taklit eder; satır numaralarını korur."""
    data = MapData()
    lines = text.replace("\r", "").split("\n")
    if lines and lines[-1] == "":
        lines.pop()

    content_started = False
    for line_number, line in enumerate(lines, start=1):
        if line.startswith(";"):
            continue
        if not content_started and not line.strip():
            continue
        if not content_started and line.startswith("@"):
            split = line.find(" ")
            if split < 2:
                data.issues.append(Issue(
                    "error", "Başlık biçimi '@anahtar değer' olmalı.",
                    line_number, 1, "header-format"))
                continue
            key = line[1:split].lower()
            value = line[split + 1:].strip()
            if not value:
                data.issues.append(Issue(
                    "error", f"@{key} başlığı boş değer içeremez.",
                    line_number, split + 2, "header-value"))
                continue
            if key == "sign":
                match = re.match(r"^([1-9])\s+(.+)$", value)
                if not match:
                    data.issues.append(Issue(
                        "error", "@sign biçimi '@sign N metin' olmalı (N: 1-9).",
                        line_number, split + 2, "sign-format"))
                else:
                    data.signs.append((match.group(1), line_number))
            else:
                data.headers[key] = value
            continue

        content_started = True
        row_index = len(data.rows)
        data.rows.append(line)
        data.source_lines.append(line_number)
        data.width = max(data.width, len(line))
        data._height = len(data.rows)
        for column, character in enumerate(line, start=1):
            if character not in ALLOWED and character not in EMPTY:
                data.issues.append(Issue(
                    "error", f"Bilinmeyen harita karakteri {character!r}.",
                    line_number, column, "unknown-character"))
    data.solid_rows = [sum(1 << x for x, char in enumerate(row) if char in SOLID)
                       for row in reversed(data.rows)]
    data.hazard_rows = [sum(1 << x for x, char in enumerate(row) if char == "^")
                        for row in reversed(data.rows)]
    for y, row in enumerate(reversed(data.rows)):
        for x, char in enumerate(row):
            if char in HOOKABLE:
                data.anchor_buckets.setdefault((x // 8, y // 8), []).append((x, y))
    return data


def _yaml_float(text: str, field_name: str, source: Path,
                default: float | None = None) -> float:
    match = re.search(rf"^\s{{2}}{re.escape(field_name)}:\s*(-?\d+(?:\.\d+)?)\s*$",
                      text, re.MULTILINE)
    if not match:
        if default is not None:
            return default
        raise ValueError(f"{source}: '{field_name}' alanı bulunamadı")
    return float(match.group(1))


def _read_fixed_delta(project_settings: Path) -> float:
    text = project_settings.read_text(encoding="utf-8")
    legacy = re.search(r"^\s*m_FixedTimestep:\s*(\d+(?:\.\d+)?)\s*$",
                       text, re.MULTILINE)
    if legacy:
        return float(legacy.group(1))
    count = re.search(r"Fixed Timestep:\s*\n\s*m_Count:\s*(\d+)", text)
    numerator = re.search(r"Fixed Timestep:.*?m_Numerator:\s*(\d+)", text, re.DOTALL)
    if count and numerator and int(numerator.group(1)) > 0:
        return int(count.group(1)) / int(numerator.group(1))
    raise ValueError(f"{project_settings}: sabit fizik adımı okunamadı")


def read_tuning(repo: Path, tuning_dir: Path | None = None,
                movement_path: Path | None = None) -> Tuning:
    tuning_dir = tuning_dir or repo / "Assets" / "_Project" / "Data" / "Tuning"
    movement_path = movement_path or tuning_dir / "PlayerMovementTuning.asset"
    grapple_path = tuning_dir / "GrappleHookTuning.asset"
    prefab_path = repo / "Assets" / "_Project" / "Prefabs" / "Player.prefab"
    movement = movement_path.read_text(encoding="utf-8")
    grapple = grapple_path.read_text(encoding="utf-8")
    prefab = prefab_path.read_text(encoding="utf-8")

    collider = re.search(r"CapsuleCollider2D:\s*(.*?)(?=^--- !u!|\Z)",
                         prefab, re.MULTILINE | re.DOTALL)
    size = re.search(r"m_Size:\s*\{x:\s*(\d+(?:\.\d+)?),\s*y:\s*(\d+(?:\.\d+)?)\}",
                     collider.group(1) if collider else "")
    if not size:
        raise ValueError(f"{prefab_path}: CapsuleCollider2D m_Size okunamadı")

    curve_section = re.search(r"pullSpeedCurve:\s*(.*?)(?=^  [A-Za-z][A-Za-z0-9]*:|\Z)",
                              grapple, re.MULTILINE | re.DOTALL)
    curve_values = re.findall(r"^\s+value:\s*(-?\d+(?:\.\d+)?)\s*$",
                              curve_section.group(1) if curve_section else "", re.MULTILINE)
    curve_min = min((float(value) for value in curve_values), default=1.0)

    return Tuning(
        gravity=_yaml_float(movement, "gravity", movement_path),
        jump_speed=_yaml_float(movement, "jumpSpeed", movement_path),
        max_run_speed=_yaml_float(movement, "maxRunSpeed", movement_path),
        var_jump_time=_yaml_float(movement, "varJumpTime", movement_path),
        half_gravity_threshold=_yaml_float(movement, "halfGravThreshold", movement_path),
        max_fall_speed=_yaml_float(movement, "maxFallSpeed", movement_path),
        fast_max_fall_speed=_yaml_float(movement, "fastMaxFallSpeed", movement_path),
        fast_max_accel=_yaml_float(movement, "fastMaxAccel", movement_path),
        run_accel=_yaml_float(movement, "runAccel", movement_path),
        run_reduce=_yaml_float(movement, "runReduce", movement_path),
        air_multiplier=_yaml_float(movement, "airMult", movement_path),
        jump_h_boost=_yaml_float(movement, "jumpHBoost", movement_path),
        launch_jump_bonus=_yaml_float(movement, "launchJumpBonus", movement_path),
        wall_jump_enabled=_yaml_float(movement, "wallJumpEnabled", movement_path) != 0,
        wall_jump_h_speed=_yaml_float(movement, "wallJumpHSpeed", movement_path),
        wall_jump_force_time=_yaml_float(movement, "wallJumpForceTime", movement_path),
        wall_slide_time=_yaml_float(movement, "wallSlideTime", movement_path),
        wall_jump_check_dist=_yaml_float(movement, "wallJumpCheckDist", movement_path),
        capsule_width=float(size.group(1)),
        capsule_height=float(size.group(2)),
        fixed_delta_time=_read_fixed_delta(repo / "ProjectSettings" / "TimeManager.asset"),
        hook_range=_yaml_float(grapple, "maxRange", grapple_path),
        pull_speed=_yaml_float(grapple, "pullSpeed", grapple_path),
        max_pull_time=_yaml_float(grapple, "maxPullTime", grapple_path),
        arrive_distance=_yaml_float(grapple, "arriveDistance", grapple_path),
        pull_curve_min=curve_min,
        exit_speed_mult=_yaml_float(grapple, "exitSpeedMult", grapple_path),
        exit_up_mult=_yaml_float(grapple, "exitUpMult", grapple_path),
        keep_faster_incoming_speed=_yaml_float(grapple, "keepFasterIncomingSpeed", grapple_path) != 0,
        post_launch_jump_window=_yaml_float(grapple, "postLaunchJumpWindow", grapple_path),
        fall_gravity_mult=_yaml_float(movement, "fallGravityMult", movement_path, 1.0),
        over_speed_decel=_yaml_float(movement, "overSpeedDecel", movement_path, 20.0),
        hook_cooldown=_yaml_float(grapple, "hookCooldown", grapple_path),
    )


def _read_studio_metrics(repo: Path) -> dict[str, float]:
    standard = (repo / "docs" / "sanat-standartlari.md").read_text(encoding="utf-8")
    number = r"([\d.,]+)"
    visual = re.search(rf"Oyuncu \(John\) görsel boyu \| {number} px \({number} karo", standard)
    view = re.search(rf"Görünen dünya \| {number} × {number} karo", standard)
    if not visual or not view:
        raise ValueError("sanat-standartlari.md §2 ölçüleri okunamadı")
    parse = lambda value: float(value.replace(",", "."))
    return {"visual_height": parse(visual.group(2)),
            "view_width": parse(view.group(1)), "view_height": parse(view.group(2))}


def emit_profiles(repo: Path, tuning_dir: Path, output_dir: Path) -> list[Path]:
    metrics = _read_studio_metrics(repo)
    output_dir.mkdir(parents=True, exist_ok=True)
    written = []
    for movement_path in sorted((tuning_dir / "MovementProfiles").glob("*.asset")):
        tuning = read_tuning(repo, tuning_dir, movement_path)
        metrics["collider_height"] = tuning.capsule_height
        payload = {"name": movement_path.stem, "tuning": asdict(tuning), **metrics}
        target = output_dir / f"{movement_path.stem}.json"
        target.write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        written.append(target)
    return written


def metrics_table(tuning: Tuning) -> str:
    full_peak, full_samples = _simulate_jump(tuning, profile_mode=True)
    short_tuning = Tuning(**{**asdict(tuning), "var_jump_time": 0.0})
    short_peak, short_samples = _simulate_jump(short_tuning, profile_mode=True)

    def gap_at(samples: list[tuple[float, float]], height: float,
                initial_speed: float) -> float | None:
        duration = _time_at_descending_height(samples, height)
        if duration is None:
            return None
        speed = initial_speed + max(0.0, tuning.jump_h_boost)
        distance = 0.0
        elapsed = 0.0
        while elapsed + EPSILON < duration:
            step = min(tuning.fixed_delta_time, duration - elapsed)
            speed = _approach(speed, tuning.max_run_speed,
                              tuning.run_accel * tuning.air_multiplier * step)
            distance += max(0.0, speed) * step
            elapsed += step
        return max(0.0, distance - tuning.capsule_width)

    def display(value: float | None) -> str:
        return "erişilemez" if value is None else f"{value:.2f} karo"

    rows = [
        ("Zıplama tepesi, tam basış", f"{full_peak:.2f} karo"),
        ("Zıplama tepesi, kısa basış", f"{short_peak:.2f} karo"),
        ("Düz boşluk, durarak", display(gap_at(full_samples, 0.0, 0.0))),
        ("Düz boşluk, koşarak", display(gap_at(full_samples, 0.0, tuning.max_run_speed))),
    ]
    for rise in (1, 2, 3):
        rows.append((f"+{rise} yükselişte boşluk, koşarak",
                     display(gap_at(full_samples, float(rise), tuning.max_run_speed))))
    wall_rise = tuning.jump_speed * tuning.wall_jump_force_time
    wall_push = tuning.wall_jump_h_speed * tuning.wall_jump_force_time
    rows.extend([
        ("Duvar zıplaması yükselişi", f"{wall_rise:.2f} karo (kuvvet penceresi)"),
        ("Duvar zıplaması yatay itişi", f"{wall_push:.2f} karo"),
        ("Kancayla düz boşluk", f"{tuning.effective_hook_range:.2f} karo (çekiş menzili)"),
        ("Kancayla yukarı tırmanış", f"{tuning.effective_hook_range:.2f} karo (azami çekiş)"),
        ("Kanca sonrası güvenli iniş mesafesi", display(gap_at(full_samples, 0.0,
                                                                 tuning.pull_speed * tuning.exit_speed_mult))),
    ])
    return "| Ölçü | Secilen |\n|---|---:|\n" + "\n".join(
        f"| {label} | {value} |" for label, value in rows)


def read_profile(path: Path) -> tuple[Tuning, dict[str, float], str]:
    payload = json.loads(path.read_text(encoding="utf-8"))
    metrics = {key: float(payload[key]) for key in
               ("visual_height", "collider_height", "view_width", "view_height")}
    return Tuning(**payload["tuning"]), metrics, str(payload.get("name", path.stem))


def _issue(data: MapData, severity: str, message: str, x: int, y: int, code: str) -> Issue:
    line, column = data.position(x, y)
    region_start = (x // int(VIEW_WIDTH)) * int(VIEW_WIDTH)
    return Issue(severity, message, line, column, code,
                 f"x={region_start}-{region_start + int(VIEW_WIDTH) - 1}")


def _body_cells(x: float, foot_y: float, tuning: Tuning) -> Iterable[tuple[int, int]]:
    center_x = x + 0.5
    left = math.floor(center_x - tuning.capsule_width / 2.0)
    right = math.floor(center_x + tuning.capsule_width / 2.0 - EPSILON)
    bottom = math.floor(foot_y + EPSILON)
    top = math.floor(foot_y + tuning.capsule_height - EPSILON)
    for cell_y in range(bottom, top + 1):
        for cell_x in range(left, right + 1):
            yield cell_x, cell_y


def is_standable(data: MapData, x: int, y: int, tuning: Tuning) -> bool:
    if data.cell(x, y - 1) not in SOLID:
        return False
    for cell_x, cell_y in _body_cells(x, y, tuning):
        if data.cell(cell_x, cell_y) in SOLID - {"W"} or data.cell(cell_x, cell_y) == "^":
            return False
    return True


def _clear_segment(data: MapData, start: tuple[float, float], end: tuple[float, float],
                   tuning: Tuning, allow_breakable: bool = True,
                   hazard_blocked: bool = True) -> tuple[bool, frozenset[tuple[int, int]]]:
    dx = end[0] - start[0]
    dy = end[1] - start[1]
    samples = max(1, math.ceil(math.hypot(dx, dy) / 0.2))
    breaks: set[tuple[int, int]] = set()
    for step in range(samples + 1):
        fraction = step / samples
        px = start[0] + dx * fraction
        py = start[1] + dy * fraction
        for cell_x, cell_y in _body_cells(px - 0.5, py, tuning):
            cell = data.cell(cell_x, cell_y)
            if cell in SOLID:
                if cell == "W" and allow_breakable:
                    breaks.add((cell_x, cell_y))
                else:
                    return False, frozenset()
            if hazard_blocked and cell == "^":
                return False, frozenset()
    return True, frozenset(breaks)


def hook_line_of_sight(data: MapData, start: tuple[float, float],
                       target_cell: tuple[int, int]) -> bool:
    """Kanca ışınının hedef hücre dışındaki katı hücreleri kesip kesmediği."""
    key = (start, target_cell)
    cached = data.los_cache.get(key)
    if cached is not None:
        return cached
    end = (target_cell[0] + 0.5, target_cell[1] + 0.5)
    dx, dy = end[0] - start[0], end[1] - start[1]
    steps = max(1, math.ceil(math.hypot(dx, dy) / 0.2))
    for step in range(1, steps):
        fraction = step / steps
        x = math.floor(start[0] + dx * fraction)
        y = math.floor(start[1] + dy * fraction)
        if (x, y) != target_cell and data.cell(x, y) in SOLID:
            data.los_cache[key] = False
            return False
    data.los_cache[key] = True
    return True


def _anchors_near(data: MapData, origin: tuple[float, float], radius: float
                  ) -> tuple[tuple[int, int], ...]:
    min_x = max(0, math.floor((origin[0] - radius) / 8))
    max_x = min((data.width - 1) // 8, math.floor((origin[0] + radius) / 8))
    min_y = max(0, math.floor((origin[1] - radius) / 8))
    max_y = min((data.height - 1) // 8, math.floor((origin[1] + radius) / 8))
    return tuple(anchor for by in range(min_y, max_y + 1)
                 for bx in range(min_x, max_x + 1)
                 for anchor in data.anchor_buckets.get((bx, by), ()))


def _overlapping_cells(data: MapData, center_x: float, foot_y: float,
                       tuning: Tuning) -> list[tuple[int, int]]:
    left = math.floor(center_x - tuning.capsule_width / 2.0)
    right = math.floor(center_x + tuning.capsule_width / 2.0 - EPSILON)
    bottom = math.floor(foot_y + EPSILON)
    top = math.floor(foot_y + tuning.capsule_height - EPSILON)
    cells = []
    left = max(0, left)
    right = min(data.width - 1, right)
    if left > right:
        return cells
    mask = ((1 << (right - left + 1)) - 1) << left
    for cell_y in range(bottom, top + 1):
        if cell_y < 0 or cell_y >= data.height or not data.solid_rows[cell_y] & mask:
            continue
        for cell_x in range(left, right + 1):
            if data.solid_rows[cell_y] & (1 << cell_x):
                cells.append((cell_x, cell_y))
    return cells


def _move_axis(data: MapData, center_x: float, foot_y: float, distance: float,
               horizontal: bool, tuning: Tuning,
               broken: set[tuple[int, int]], anchor: tuple[int, int] | None = None
               ) -> tuple[float, float, set[tuple[int, int]], set[tuple[int, int]], bool]:
    """Gövdeyi bir eksende süpürür; W geçişte kırılmış sayılır."""
    if abs(distance) <= EPSILON:
        return center_x, foot_y, EMPTY_CELLS, EMPTY_CELLS, False
    steps = max(1, math.ceil(abs(distance) / 0.08))
    step = distance / steps
    touched: set[tuple[int, int]] | None = None
    hazards: set[tuple[int, int]] | None = None
    for _ in range(steps):
        next_x = center_x + step if horizontal else center_x
        next_y = foot_y if horizontal else foot_y + step
        collision = [cell for cell in _overlapping_cells(data, next_x, next_y, tuning)
                     if cell not in broken]
        left = max(0, math.floor(next_x - tuning.capsule_width / 2.0))
        right = min(data.width - 1,
                    math.floor(next_x + tuning.capsule_width / 2.0 - EPSILON))
        bottom = math.floor(next_y + EPSILON)
        top = math.floor(next_y + tuning.capsule_height - EPSILON)
        if left <= right:
            mask = ((1 << (right - left + 1)) - 1) << left
            for cell_y in range(max(0, bottom), min(data.height - 1, top) + 1):
                hits = data.hazard_rows[cell_y] & mask
                if hits:
                    if hazards is None:
                        hazards = set()
                    while hits:
                        bit = hits & -hits
                        hazards.add((bit.bit_length() - 1, cell_y))
                        hits ^= bit
        if hazards:
            return center_x, foot_y, touched or EMPTY_CELLS, hazards, False
        if collision:
            anchor_hit = anchor is not None and anchor in collision
            new_breaks = {(x, y) for x, y in collision
                          if data.cell(x, y) == "W" and (x, y) != anchor}
            if new_breaks:
                broken.update(new_breaks)
                if touched is None:
                    touched = set()
                touched.update(new_breaks)
                collision = [cell for cell in collision if cell not in new_breaks]
                if not collision:
                    center_x, foot_y = next_x, next_y
                    continue
            hits = set(collision)
            if touched:
                hits.update(touched)
            return center_x, foot_y, hits, hazards or EMPTY_CELLS, anchor_hit
        center_x, foot_y = next_x, next_y
    return center_x, foot_y, touched or EMPTY_CELLS, hazards or EMPTY_CELLS, False


def _simulate_grapple(data: MapData, source: tuple[int, int], anchor: tuple[int, int],
                      target_point: tuple[float, float], tuning: Tuning,
                      responsive_air_control: bool = False,
                      start_position: tuple[float, float] | None = None,
                      initial_broken: set[tuple[int, int]] | None = None,
                      allow_air_hook: bool = True,
                      hook_targets: tuple[tuple[int, int], ...] = ()
                      ) -> tuple[set[tuple[int, int]], frozenset[tuple[int, int]]]:
    """Kanca çekişini, gövde süpürmesini ve tek bir fırlama uçuşunu örnekler."""
    dt = tuning.fixed_delta_time
    if dt <= 0 or tuning.pull_speed <= 0:
        return set(), frozenset()

    center_x, foot_y = start_position or (source[0] + 0.5, float(source[1]))
    body_center_y = foot_y + tuning.capsule_height / 2.0
    broken = set(initial_broken or ())
    incoming = (0.0, 0.0)
    pull_elapsed = 0.0
    launch_direction: tuple[float, float] | None = None
    max_pull_steps = math.ceil(tuning.max_pull_time / dt) + 1

    for _ in range(max_pull_steps):
        offset_x = target_point[0] - center_x
        offset_y = target_point[1] - body_center_y
        remaining = math.hypot(offset_x, offset_y)
        if remaining <= tuning.arrive_distance + EPSILON or pull_elapsed >= tuning.max_pull_time:
            if remaining <= EPSILON:
                break
            launch_direction = (offset_x / remaining, offset_y / remaining)
            break

        direction = (offset_x / remaining, offset_y / remaining)
        launch_direction = direction
        speed = tuning.pull_speed * tuning.pull_curve_min
        projected = incoming[0] * direction[0] + incoming[1] * direction[1]
        if tuning.keep_faster_incoming_speed:
            speed = max(speed, projected)
        dx, dy = direction[0] * speed * dt, direction[1] * speed * dt

        center_x, foot_y, hit_x, hazards, anchor_hit_x = _move_axis(
            data, center_x, foot_y, dx, True, tuning, broken, anchor)
        if hazards:
            return set(), frozenset(broken)
        if anchor_hit_x:
            break
        center_x, foot_y, hit_y, hazards, anchor_hit_y = _move_axis(
            data, center_x, foot_y, dy, False, tuning, broken, anchor)
        if hazards:
            return set(), frozenset(broken)
        if anchor_hit_y:
            break

        blocked_x = {cell for cell in hit_x if data.cell(*cell) != "W"}
        blocked_y = {cell for cell in hit_y if data.cell(*cell) != "W"}
        if blocked_x or blocked_y:
            # Kare yüzeylerde teğet izdüşümünün güvenli, eksenlere hizalı yaklaşımı.
            incoming = (0.0 if blocked_x else direction[0] * speed,
                        0.0 if blocked_y else direction[1] * speed)
            if math.hypot(*incoming) <= EPSILON:
                break
        else:
            incoming = (direction[0] * speed, direction[1] * speed)
        body_center_y = foot_y + tuning.capsule_height / 2.0
        pull_elapsed += dt
    else:
        return set(), frozenset(broken)

    if launch_direction is None:
        return set(), frozenset(broken)

    vx = launch_direction[0] * tuning.pull_speed * tuning.exit_speed_mult
    vy = launch_direction[1] * tuning.pull_speed * tuning.exit_speed_mult
    if launch_direction[1] > 0:
        vy *= tuning.exit_up_mult
    if responsive_air_control:
        return _simulate_grapple_flight(data, source, (center_x, foot_y), (vx, vy),
                                        broken, tuning, hook_targets=hook_targets,
                                        allow_air_hook=allow_air_hook)
    landing_nodes: set[tuple[int, int]] = set()
    max_flight_steps = math.ceil(3.0 / dt)
    breakables = set(broken)

    # Fırlamada zıplama penceresi ve üç sabit yatay girdi olasılığı taranır.
    for jump_on_launch in (False, True):
        for input_choice in (-1.0, 0.0, 1.0):
            branch_x, branch_y = center_x, foot_y
            branch_vx, branch_vy = vx, vy
            branch_broken = set(broken)
            momentum_time = tuning.post_launch_jump_window
            variable_time = tuning.var_jump_time if jump_on_launch else 0.0
            variable_speed = 0.0
            if jump_on_launch:
                branch_vy = max(branch_vy, tuning.jump_speed) + tuning.launch_jump_bonus
                variable_speed = branch_vy

            for _ in range(max_flight_steps):
                momentum_time = max(0.0, momentum_time - dt)
                move_input = input_choice
                control = tuning.air_multiplier
                accel = tuning.run_accel * control * dt
                reduce = tuning.run_reduce * control * dt
                if (abs(branch_vx) > tuning.max_run_speed and move_input != 0 and
                        move_input == math.copysign(1.0, branch_vx)):
                    branch_vx = (max(tuning.max_run_speed, branch_vx - reduce) if branch_vx > 0
                                 else min(-tuning.max_run_speed, branch_vx + reduce))
                elif (abs(branch_vx) > tuning.max_run_speed and move_input == 0 and
                      momentum_time > 0):
                    branch_vx = (max(0.0, branch_vx - reduce) if branch_vx > 0
                                 else min(0.0, branch_vx + reduce))
                else:
                    target_vx = move_input * tuning.max_run_speed
                    branch_vx = (min(branch_vx + accel, target_vx) if branch_vx < target_vx
                                 else max(branch_vx - accel, target_vx))

                old_foot_y = branch_y
                branch_x, branch_y, hit_x, hazards, _ = _move_axis(
                    data, branch_x, branch_y, branch_vx * dt, True,
                    tuning, branch_broken)
                if hazards:
                    breakables.update(branch_broken)
                    break
                if any(data.cell(*cell) != "W" for cell in hit_x):
                    branch_vx = 0.0

                jump_held = variable_time > 0
                gravity_scale = (0.5 if jump_held and
                                 abs(branch_vy) < tuning.half_gravity_threshold else 1.0)
                branch_vy = max(branch_vy - tuning.gravity * gravity_scale * dt,
                                -tuning.max_fall_speed)
                if variable_time > 0:
                    branch_vy = max(branch_vy, variable_speed)
                    variable_time = max(0.0, variable_time - dt)
                branch_x, branch_y, hit_y, hazards, _ = _move_axis(
                    data, branch_x, branch_y, branch_vy * dt, False,
                    tuning, branch_broken)
                if hazards:
                    breakables.update(branch_broken)
                    break
                blocked_y = {cell for cell in hit_y if data.cell(*cell) != "W"}
                if blocked_y:
                    if branch_vy < 0:
                        candidate_y = round(branch_y)
                        candidate_x = round(branch_x - 0.5)
                        if (abs(branch_y - candidate_y) <= 0.2 and
                                is_standable(data, candidate_x, candidate_y, tuning)):
                            landing_nodes.add((candidate_x, candidate_y))
                            breakables.update(branch_broken)
                            break
                    branch_vy = 0.0
                if branch_y < -tuning.capsule_height:
                    breakables.update(branch_broken)
                    break
                # Bir uçuş kenarı ilk güvenli inişinde biter; sonraki yürüme/düşüş ayrı kenardır.
                if branch_y < old_foot_y and abs(branch_vy) <= EPSILON:
                    candidate_y = round(branch_y)
                    candidate_x = round(branch_x - 0.5)
                    if is_standable(data, candidate_x, candidate_y, tuning):
                        landing_nodes.add((candidate_x, candidate_y))
                        breakables.update(branch_broken)
                        break
            else:
                breakables.update(branch_broken)

    return landing_nodes, frozenset(breakables)


def _simulate_grapple_flight(data: MapData, source: tuple[int, int],
                             origin: tuple[float, float], velocity: tuple[float, float],
                             initial_broken: set[tuple[int, int]], tuning: Tuning,
                             hook_targets: tuple[tuple[int, int], ...] = (),
                             allow_air_hook: bool = True,
                             initial_hook_cooldown: float | None = None,
                             normal_jump: bool = False,
                             max_flight_time: float = 3.0
                             ) -> tuple[set[tuple[int, int]], frozenset[tuple[int, int]]]:
    """Kanca uçuşunda her 0.1 saniyede girdiyi yeniden seçip durumları budar."""
    dt = tuning.fixed_delta_time
    if dt <= 0:
        return set(), frozenset(initial_broken)
    landing_nodes: set[tuple[int, int]] = set()
    breakables = set(initial_broken)
    decision_steps = max(1, round(DYNAMIC_INPUT_INTERVAL / dt))
    max_steps = math.ceil(max_flight_time / dt)

    jump_modes = (True,) if normal_jump else (False, True)
    for jump_on_launch in jump_modes:
        launch_vy = velocity[1]
        variable_time = tuning.var_jump_time if jump_on_launch else 0.0
        variable_speed = 0.0
        if jump_on_launch:
            launch_vy = max(launch_vy, tuning.jump_speed)
            if not normal_jump:
                launch_vy += tuning.launch_jump_bonus
            variable_speed = launch_vy
        states = [(origin[0], origin[1], velocity[0], launch_vy,
                   (0.0 if normal_jump else tuning.post_launch_jump_window),
                   variable_time, variable_speed, frozenset(initial_broken), 0.0,
                   (0.0 if normal_jump else
                    (tuning.hook_cooldown if initial_hook_cooldown is None
                     else initial_hook_cooldown)), False)]

        for step_index in range(max_steps):
            candidates = []
            hook_state_indexes = {
                round(index * (len(states) - 1) / max(1, AIR_HOOK_STATE_BUDGET - 1))
                for index in range(min(AIR_HOOK_STATE_BUDGET, len(states)))}
            for state_index, state in enumerate(states):
                (branch_x, branch_y, branch_vx, branch_vy, momentum_time,
                 variable_remaining, held_speed, broken_cells, old_action,
                 hook_cooldown, hook_used) = state
                actions = (-1.0, 0.0, 1.0) if step_index % decision_steps == 0 else (old_action,)
                for move_input in actions:
                    x, y, vx, vy = branch_x, branch_y, branch_vx, branch_vy
                    momentum = max(0.0, momentum_time - dt)
                    remaining = variable_remaining
                    broken = set(broken_cells)
                    control = tuning.air_multiplier
                    accel = tuning.run_accel * control * dt
                    reduce = tuning.run_reduce * control * dt
                    if normal_jump and step_index == 0:
                        vx += move_input * tuning.jump_h_boost
                    if (abs(vx) > tuning.max_run_speed and move_input != 0 and
                            move_input == math.copysign(1.0, vx)):
                        target = math.copysign(tuning.max_run_speed, vx)
                        vx = _approach(vx, target, reduce)
                    elif (abs(vx) > tuning.max_run_speed and move_input == 0 and
                          momentum > 0):
                        vx = _approach(vx, 0.0,
                                       tuning.run_reduce * control * dt)
                    else:
                        vx = _approach(vx, move_input * tuning.max_run_speed, accel)

                    old_y = y
                    x, y, hit_x, hazards, _ = _move_axis(
                        data, x, y, vx * dt, True, tuning, broken)
                    if hazards:
                        breakables.update(broken)
                        continue
                    if any(data.cell(*cell) != "W" for cell in hit_x):
                        vx = 0.0

                    gravity_scale = (tuning.fall_gravity_mult if vy <= 0 else
                                     (0.5 if remaining > 0 and
                                      abs(vy) < tuning.half_gravity_threshold else 1.0))
                    vy = max(vy - tuning.gravity * gravity_scale * dt,
                             -tuning.max_fall_speed)
                    if remaining > 0:
                        vy = max(vy, held_speed)
                        remaining = max(0.0, remaining - dt)
                    x, y, hit_y, hazards, _ = _move_axis(
                        data, x, y, vy * dt, False, tuning, broken)
                    if hazards:
                        breakables.update(broken)
                        continue
                    blocked_y = {cell for cell in hit_y if data.cell(*cell) != "W"}
                    if blocked_y:
                        if vy < 0:
                            candidate_y = round(y)
                            candidate_x = round(x - 0.5)
                            if (abs(y - candidate_y) <= 0.2 and
                                    is_standable(data, candidate_x, candidate_y, tuning)):
                                landing_nodes.add((candidate_x, candidate_y))
                                breakables.update(broken)
                                continue
                        vy = 0.0
                    if y < -tuning.capsule_height:
                        breakables.update(broken)
                        continue
                    if y < old_y and abs(vy) <= EPSILON:
                        candidate_y = round(y)
                        candidate_x = round(x - 0.5)
                        if is_standable(data, candidate_x, candidate_y, tuning):
                            landing_nodes.add((candidate_x, candidate_y))
                            breakables.update(broken)
                            continue
                    next_hook_cooldown = max(0.0, hook_cooldown - dt)
                    if (allow_air_hook and not hook_used and next_hook_cooldown <= 0 and
                            (step_index + 1) % decision_steps == 0 and hook_targets and
                            state_index in hook_state_indexes):
                        facing = move_input if move_input else (1 if vx >= 0 else -1)
                        hand = (x + facing * 0.5, y + tuning.capsule_height / 2.0)
                        local_targets = _anchors_near(data, hand, tuning.hook_range)
                        targets = _nearest_visible_anchors(
                            data, hand, local_targets, tuning, AIR_HOOK_TARGET_BUDGET)
                        for hook_anchor in targets:
                            hook_point = (min(max(hand[0], float(hook_anchor[0])), hook_anchor[0] + 1.0),
                                          min(max(hand[1], float(hook_anchor[1])), hook_anchor[1] + 1.0))
                            hook_source = (round(x - 0.5), round(y))
                            hook_landings, hook_breaks = _simulate_grapple(
                                data, hook_source, hook_anchor, hook_point, tuning,
                                responsive_air_control=True, start_position=(x, y),
                                initial_broken=broken, allow_air_hook=False,
                                hook_targets=hook_targets)
                            landing_nodes.update(hook_landings)
                            breakables.update(hook_breaks)
                        if targets:
                            # HookLaunched durumunda ip dönene kadar tekrar atış yapılamaz.
                            hook_used = True
                    candidates.append((x, y, vx, vy, momentum, remaining, held_speed,
                                       frozenset(broken), move_input,
                                       next_hook_cooldown, hook_used))

            # Aynı fizik karesindeki yakın konum/hız durumları eşdeğer kabul edilir.
            pruned = {}
            for state in candidates:
                (x, y, vx, vy, momentum, remaining, held_speed, broken, action,
                 hook_cooldown, hook_used) = state
                next_step_branches = (step_index + 1) % decision_steps == 0
                key = (round(x * 2), round(y * 2), round(vx / 1.5),
                       round(vy / 1.5), round(remaining / dt),
                       round(momentum / dt), round(hook_cooldown / dt), hook_used,
                       broken, 0 if next_step_branches else action)
                pruned.setdefault(key, state)
            states = list(pruned.values())
            if len(states) > DYNAMIC_MAX_STATES:
                states.sort(key=lambda state: (state[0], state[1], state[2], state[3]))
                stride = (len(states) - 1) / (DYNAMIC_MAX_STATES - 1)
                states = [states[round(index * stride)]
                          for index in range(DYNAMIC_MAX_STATES)]
            if not states:
                break

    return landing_nodes, frozenset(breakables)


def _simulate_jump_with_air_hook(data: MapData, source: tuple[int, int],
                                 tuning: Tuning,
                                 hook_targets: tuple[tuple[int, int], ...]
                                 ) -> set[tuple[int, int]]:
    peak, samples = _simulate_jump(tuning, profile_mode=True)
    airtime = _time_at_descending_height(samples, 0.0) or 1.0
    landings, _ = _simulate_grapple_flight(
        data, source, (source[0] + 0.5, float(source[1])), (0.0, tuning.jump_speed),
        set(), tuning, hook_targets=hook_targets, allow_air_hook=True,
        initial_hook_cooldown=0.0, normal_jump=True,
        max_flight_time=min(2.0, airtime))
    return landings


def _approach(current: float, target: float, amount: float) -> float:
    if current < target:
        return min(current + amount, target)
    return max(current - amount, target)


def _nearest_visible_anchors(data: MapData, origin: tuple[float, float],
                             anchors: tuple[tuple[int, int], ...], tuning: Tuning,
                             limit: int = AIR_HOOK_TARGET_BUDGET
                             ) -> list[tuple[int, int]]:
    visible = []
    for anchor in anchors:
        ax, ay = anchor
        point = (min(max(origin[0], float(ax)), ax + 1.0),
                 min(max(origin[1], float(ay)), ay + 1.0))
        distance = math.dist(origin, point)
        if (distance > EPSILON and distance <= tuning.hook_range + EPSILON and
                hook_line_of_sight(data, origin, anchor)):
            visible.append((distance, anchor))
    visible.sort(key=lambda item: (item[0], item[1]))
    return [anchor for _, anchor in visible[:limit]]


def _simulate_jump(tuning: Tuning, profile_mode: bool = False) -> tuple[float, list[tuple[float, float]]]:
    dt = tuning.fixed_delta_time
    if dt <= 0 or tuning.gravity <= 0 or tuning.jump_speed <= 0:
        return 0.0, [(0.0, 0.0)]
    velocity = tuning.jump_speed
    remaining = tuning.var_jump_time
    height = 0.0
    peak = 0.0
    time = 0.0
    samples = [(time, height)]
    max_steps = max(1, int(30.0 / dt))
    for _ in range(max_steps):
        if velocity <= 0 and height <= 0:
            break
        if profile_mode and velocity <= 0:
            gravity_scale = tuning.fall_gravity_mult
        else:
            gravity_scale = (0.5 if abs(velocity) < tuning.half_gravity_threshold else 1.0)
        velocity = max(velocity - tuning.gravity * gravity_scale * dt,
                       -tuning.max_fall_speed)
        if remaining > 0:
            velocity = max(velocity, tuning.jump_speed)
            remaining = max(0.0, remaining - dt)
        height += velocity * dt
        time += dt
        peak = max(peak, height)
        samples.append((time, height))
    return peak, samples


def _time_at_descending_height(samples: list[tuple[float, float]], target_height: float) -> float | None:
    peak_seen = False
    previous_time, previous_height = samples[0]
    for time, height in samples[1:]:
        if height >= target_height:
            peak_seen = True
        if peak_seen and height <= target_height and time > previous_time:
            if height == previous_height:
                return time
            blend = (target_height - previous_height) / (height - previous_height)
            if 0 <= blend <= 1:
                return previous_time + (time - previous_time) * blend
        previous_time, previous_height = time, height
    return None


def _horizontal_jump_distance(tuning: Tuning, duration: float) -> float:
    dt = tuning.fixed_delta_time
    speed = max(0.0, tuning.max_run_speed) + max(0.0, tuning.jump_h_boost)
    distance = 0.0
    elapsed = 0.0
    while elapsed + EPSILON < duration:
        step = min(dt, duration - elapsed)
        if speed > tuning.max_run_speed:
            speed = max(tuning.max_run_speed,
                        speed - tuning.run_reduce * tuning.air_multiplier * step)
        else:
            speed = min(tuning.max_run_speed,
                        speed + tuning.run_accel * tuning.air_multiplier * step)
        distance += speed * step
        elapsed += step
    return distance


def _fall_samples(tuning: Tuning, drop: int) -> list[tuple[float, float]]:
    dt = tuning.fixed_delta_time
    if dt <= 0 or tuning.gravity <= 0:
        return [(0.0, 0.0)]
    velocity = 0.0
    distance = 0.0
    elapsed = 0.0
    samples = [(elapsed, distance)]
    max_steps = max(1, int(30.0 / dt))
    for _ in range(max_steps):
        velocity = max(velocity - tuning.gravity * tuning.fall_gravity_mult * dt,
                       -tuning.max_fall_speed)
        distance -= velocity * dt
        elapsed += dt
        samples.append((elapsed, distance))
        if distance >= drop:
            return samples
    return samples


def _time_for_fall(samples: list[tuple[float, float]], drop: float) -> float | None:
    previous_time, previous_distance = samples[0]
    for time, distance in samples[1:]:
        if distance >= drop:
            delta = distance - previous_distance
            blend = (drop - previous_distance) / delta if delta else 1.0
            return previous_time + (time - previous_time) * blend
        previous_time, previous_distance = time, distance
    return None


def _fall_path(data: MapData, source: tuple[int, int], destination: tuple[int, int],
               tuning: Tuning, fall_time: float) -> frozenset[tuple[int, int]] | None:
    sx, sy = source
    tx, ty = destination
    start = (sx + 0.5, float(sy))
    end = (tx + 0.5, float(ty))

    # Önce düz düşüş yolunu dener.
    clear, breaks = _clear_segment(data, start, end, tuning)
    if clear:
        return breaks

    # Kenardan düşerken gövde destek karosunu temizleyene kadar önce yatay yürür.
    for direction in (-1, 1):
        support_edge = sx
        while data.cell(support_edge + direction, sy - 1) in SOLID:
            support_edge += direction
        if direction > 0:
            edge_world_x = support_edge + 1.0 + tuning.capsule_width / 2.0 + 0.05
        else:
            edge_world_x = support_edge - tuning.capsule_width / 2.0 - 0.05
        walk_clear, walk_breaks = _clear_segment(
            data, start, (edge_world_x, float(sy)), tuning)
        if not walk_clear:
            continue
        air_distance = abs(end[0] - edge_world_x)
        if air_distance > tuning.max_run_speed * fall_time + EPSILON:
            continue
        air_clear, air_breaks = _clear_segment(
            data, (edge_world_x, float(sy)), end, tuning)
        if air_clear:
            return frozenset(walk_breaks | air_breaks)
    return None


def _sample_jump_path(data: MapData, source: tuple[int, int], destination: tuple[int, int],
                      samples: list[tuple[float, float]], landing_time: float,
                      tuning: Tuning) -> tuple[bool, frozenset[tuple[int, int]]]:
    dx = destination[0] - source[0]
    previous_t = 0.0
    breaks: set[tuple[int, int]] = set()
    for time, height in samples:
        if time > landing_time + EPSILON:
            break
        progress = min(1.0, time / landing_time) if landing_time > 0 else 1.0
        x = source[0] + 0.5 + dx * progress
        y = source[1] + height
        ok, found = _clear_segment(data, (x, y), (x, y), tuning)
        if not ok:
            return False, frozenset()
        breaks.update(found)
        previous_t = time
    if previous_t < landing_time:
        y = destination[1]
        x = destination[0] + 0.5
        ok, found = _clear_segment(data, (x, y), (x, y), tuning)
        if not ok:
            return False, frozenset()
        breaks.update(found)
    return True, frozenset(breaks)


def _wall_run(data: MapData, x: int, y0: int, y1: int, side: int) -> bool:
    wall_x = x + side
    for y in range(y0, y1):
        if data.cell(wall_x, y) not in SOLID:
            return False
    return y1 > y0


def _can_wall_climb(data: MapData, node: tuple[int, int], target_y: int,
                    tuning: Tuning) -> bool:
    if not tuning.wall_jump_enabled or tuning.wall_jump_h_speed <= 0:
        return False
    x, y = node
    moves_one_body_width = (tuning.wall_jump_h_speed * tuning.wall_jump_force_time
                            >= tuning.capsule_width)
    left_wall = _wall_run(data, x, y, target_y, -1)
    right_wall = _wall_run(data, x, y, target_y, 1)
    if moves_one_body_width and (left_wall or right_wall):
        return True
    # 1 u/s yatay duvar zıplamasında tırmanış ancak karşı duvarlı dar bir bacada sayılır.
    return left_wall and right_wall


def _air_hook_edges(data: MapData, source: tuple[int, int], nodes: set[tuple[int, int]],
                    anchors: tuple[tuple[int, int], ...], tuning: Tuning
                    ) -> list[Edge]:
    x, y = source
    peak, jump_samples = _simulate_jump(tuning, profile_mode=True)
    airtime = _time_at_descending_height(jump_samples, 0.0) or 1.0
    jump_distance = _horizontal_jump_distance(tuning, airtime)
    jump_origin = (x + 0.5, y + tuning.capsule_height / 2.0)
    max_anchor_distance = tuning.hook_range + max(jump_distance, peak)
    possible_air_targets = tuple(
        anchor for anchor in _anchors_near(data, jump_origin, max_anchor_distance)
        if math.dist(jump_origin, (anchor[0] + 0.5, anchor[1] + 0.5))
        <= max_anchor_distance + EPSILON and
        (math.dist(jump_origin, (anchor[0] + 0.5, anchor[1] + 0.5)) >
         tuning.hook_range + EPSILON or
         not hook_line_of_sight(data, jump_origin, anchor)))
    possible_air_targets = tuple(sorted(
        possible_air_targets,
        key=lambda anchor: (math.dist(jump_origin,
                                      (anchor[0] + 0.5, anchor[1] + 0.5)), anchor)))[:AIR_HOOK_TARGET_BUDGET]
    if not possible_air_targets:
        return []
    landings = _simulate_jump_with_air_hook(data, source, tuning, possible_air_targets)
    return [Edge(target) for target in landings if target in nodes and target != source]


def _make_graph(data: MapData, tuning: Tuning, profile_mode: bool = False,
                defer_air_hooks: bool = False, air_hooks_enabled: bool | None = None
                ) -> tuple[dict[tuple[int, int], list[Edge]], set[tuple[int, int]]]:
    nodes = {(x, y) for y in range(data.height) for x in range(data.width)
             if is_standable(data, x, y, tuning)}
    by_y: dict[int, set[int]] = defaultdict(set)
    for x, y in nodes:
        by_y[y].add(x)
    graph: dict[tuple[int, int], list[Edge]] = {node: [] for node in nodes}
    peak, jump_samples = _simulate_jump(tuning, profile_mode)
    anchors = tuple((x, y) for y in range(data.height) for x in range(data.width)
                    if data.cell(x, y) in HOOKABLE)
    airtime = _time_at_descending_height(jump_samples, 0.0) or 1.0
    jump_distance = _horizontal_jump_distance(tuning, airtime)

    def add_edge(source: tuple[int, int], destination: tuple[int, int],
                 breaks: frozenset[tuple[int, int]] = frozenset()) -> None:
        if source != destination:
            graph[source].append(Edge(destination, breaks))

    for source in nodes:
        x, y = source
        start = (x + 0.5, float(y))

        # Yürüme: aynı seviyedeki komşu durulabilir hücreler.
        for target_x in (x - 1, x + 1):
            target = (target_x, y)
            if target not in nodes:
                continue
            ok, breaks = _clear_segment(data, start, (target_x + 0.5, float(y)), tuning)
            if ok:
                add_edge(source, target, breaks)

        # Düşüş: düşey mesafe sınırsızdır; yatay hareket düşüş süresiyle sınırlanır.
        for target_y in range(y - 1, -1, -1):
            fall = _fall_samples(tuning, y - target_y)
            fall_time = _time_for_fall(fall, y - target_y)
            if fall_time is None:
                continue
            max_dx = tuning.max_run_speed * fall_time
            min_x = math.ceil(x - max_dx)
            max_x = math.floor(x + max_dx)
            for target_x in by_y[target_y]:
                if target_x < min_x or target_x > max_x:
                    continue
                target = (target_x, target_y)
                breaks = _fall_path(data, source, target, tuning, fall_time)
                if breaks is not None:
                    add_edge(source, target, breaks)

        # Zıplama: tam basılı, ayarlardan simüle edilmiş yay ve havadaki menzil.
        for rise in range(0, int(math.floor(peak + EPSILON)) + 1):
            target_y = y + rise
            landing_time = _time_at_descending_height(jump_samples, float(rise))
            if landing_time is None:
                continue
            max_dx = _horizontal_jump_distance(tuning, landing_time)
            min_x = math.ceil(x - max_dx)
            max_x = math.floor(x + max_dx)
            for target_x in by_y[target_y]:
                if target_x < min_x or target_x > max_x:
                    continue
                target = (target_x, target_y)
                if target == source:
                    continue
                dx = target_x - x
                # Hareket yolunu yükseklik simülasyonuna göre temkinli örnekle.
                path_samples = [(time, height) for time, height in jump_samples
                                if time <= landing_time + EPSILON]
                ok, breaks = _sample_jump_path(data, source, target, path_samples,
                                               landing_time, tuning)
                if ok:
                    add_edge(source, target, breaks)

        # Yüksek hızda tek duvar boyunca tekrar zıplanıp duvar tepesine çıkılabilir.
        # Düşük hızda aynı yükseklik ancak karşı duvarlı dar bacada kabul edilir.
        minimum_climb_y = y + int(math.floor(peak + EPSILON)) + 1
        forced_wall_distance = tuning.wall_jump_h_speed * tuning.wall_jump_force_time
        can_escape_single_wall = forced_wall_distance >= tuning.capsule_width
        for target_y in range(minimum_climb_y, data.height):
            for target_x in by_y[target_y]:
                target = (target_x, target_y)
                if can_escape_single_wall:
                    if abs(target_x - x) > forced_wall_distance + EPSILON:
                        continue
                    if (_wall_run(data, x, y, target_y, -1) or
                            _wall_run(data, x, y, target_y, 1)):
                        clear, breaks = _clear_segment(
                            data, start, (target_x + 0.5, float(target_y)), tuning)
                        if clear:
                            add_edge(source, target, breaks)
                elif target_x == x and _can_wall_climb(data, source, target_y, tuning):
                    clear, breaks = _clear_segment(
                        data, start, (target_x + 0.5, float(target_y)), tuning)
                    if clear:
                        add_edge(source, target, breaks)

    if air_hooks_enabled is None:
        air_hooks_enabled = profile_mode
    if air_hooks_enabled and not defer_air_hooks:
        for source in nodes:
            for edge in _air_hook_edges(data, source, nodes, anchors, tuning):
                add_edge(source, edge.destination)

    # Kanca yüzeyleri yalnız #, % ve W'dir. X hem hedef hem de görüş engelleyicisidir.
    for source in nodes:
        sx, sy = source
        start_center = (sx + 0.5, sy + tuning.capsule_height / 2.0)
        for anchor in _anchors_near(data, start_center, tuning.hook_range):
            ax, ay = anchor
            target_point = (min(max(start_center[0], float(ax)), ax + 1.0),
                            min(max(start_center[1], float(ay)), ay + 1.0))
            distance = math.dist(start_center, target_point)
            if distance <= EPSILON or distance > tuning.hook_range + EPSILON:
                continue
            if not hook_line_of_sight(data, start_center, anchor):
                continue
            landings, breaks = _simulate_grapple(
                data, source, anchor, target_point, tuning, profile_mode,
                allow_air_hook=(profile_mode if air_hooks_enabled is None
                                else air_hooks_enabled),
                hook_targets=anchors)
            for target in landings:
                if target in nodes:
                    add_edge(source, target, breaks)

    return graph, nodes


def _check_signs(data: MapData, issues: list[Issue]) -> None:
    map_signs = {str(number) for number in range(1, 10)
                 if data.positions(str(number))}
    header_signs = [number for number, _ in data.signs]
    for number, line in data.signs:
        if header_signs.count(number) > 1:
            issues.append(Issue("warning", f"@sign {number} birden fazla tanımlanmış.",
                                line, 1, "duplicate-sign"))
    for number in sorted(map_signs - set(header_signs)):
        x, y = data.positions(number)[0]
        issues.append(_issue(data, "warning",
                             f"Haritada {number} tabelası var, @sign başlığı eksik.",
                             x, y, "missing-sign"))
    for number, line in data.signs:
        if number not in map_signs:
            issues.append(Issue("warning", f"@sign {number} haritada kullanılmıyor.",
                                line, 1, "unused-sign"))


def _check_arena(data: MapData, boss: tuple[int, int], issues: list[Issue]) -> None:
    bx, by = boss
    left = bx - (BOSS_COLUMN - 1)
    mismatch: tuple[int, int, str] | None = None
    for row_index, expected_row in enumerate(BOSS_ARENA_PATTERN):
        y = by + BOSS_ARENA_HEIGHT - 1 - row_index
        for offset, expected in enumerate(expected_row):
            actual = data.cell(left + offset, y) in SOLID
            expected_solid = expected == "#"
            if actual != expected_solid:
                mismatch = (left + offset, y, "iç boşluk/duvar deseni")
                break
        if mismatch:
            break
    if mismatch is None:
        for x in range(left, left + BOSS_ARENA_WIDTH):
            if data.cell(x, by - 1) not in SOLID:
                mismatch = (x, by - 1, "zemin")
                break
            if data.cell(x, by + BOSS_ARENA_HEIGHT) not in SOLID:
                mismatch = (x, by + BOSS_ARENA_HEIGHT, "tavan")
                break
    if mismatch is None:
        side_columns = [
            *range(left - BOSS_SIDE_WALL_THICKNESS, left),
            *range(left + BOSS_ARENA_WIDTH, left + BOSS_ARENA_WIDTH + BOSS_SIDE_WALL_THICKNESS),
        ]
        for offset in range(BOSS_ARENA_HEIGHT):
            should_be_solid = offset >= BOSS_SIDE_WALL_START_OFFSET
            for x in side_columns:
                if (data.cell(x, by + offset) in SOLID) != should_be_solid:
                    mismatch = (x, by + offset, "yan duvar deseni")
                    break
            if mismatch:
                break
    if mismatch:
        x, y, area = mismatch
        issues.append(_issue(data, "error",
                             f"Boss arenası HEAD'deki 28x12 deseniyle uyuşmuyor ({area}); "
                             f"B merkez 15. sütunda olmalı.",
                             x, y, "boss-arena-pattern"))


def _check_structure(data: MapData, issues: list[Issue], checkpoint_max_distance: int) -> None:
    starts = data.positions("S")
    bosses = data.positions("B")
    exits = data.positions("E")
    checkpoints = data.positions("C")

    if len(starts) != 1:
        x, y = starts[0] if starts else (0, max(0, data.height - 1))
        issues.append(_issue(data, "error", f"Haritada tam bir S olmalı; bulunan: {len(starts)}.",
                             x, y, "start-count"))
    if not bosses:
        issues.append(_issue(data, "error", "Haritada en az bir B olmalı.", 0, max(0, data.height - 1), "boss-missing"))
    if not exits:
        issues.append(_issue(data, "error", "Haritada en az bir E olmalı.", 0, max(0, data.height - 1), "exit-missing"))

    _check_signs(data, issues)

    if len(starts) == 1:
        x, y = starts[0]
        if data.cell(x, y) in SOLID or data.cell(x, y + 1) in SOLID or data.cell(x, y) == "^":
            issues.append(_issue(data, "error", "Oyuncu S konumunda iki karo yüksekliğinde boş alana sığmıyor.",
                                 x, y, "start-clearance"))
        elif data.cell(x, y - 1) not in SOLID:
            issues.append(_issue(data, "error", "Oyuncu S konumunda zemine basmıyor.",
                                 x, y, "start-floor"))

    for character in "Cwtb":
        for x, y in data.positions(character):
            if data.cell(x, y - 1) not in SOLID:
                label = "Checkpoint" if character == "C" else f"Düşman {character}"
                issues.append(_issue(data, "warning", f"{label} altında zemin yok; havada görünüyor.",
                                     x, y, "missing-ground"))

    if starts and bosses:
        start_x = starts[0][0]
        boss_x = min((x for x, _ in bosses if x > start_x), default=None)
        if boss_x is not None:
            in_order = sorted((x, y) for x, y in checkpoints if start_x < x < boss_x)
            if in_order:
                markers = [(start_x, starts[0][1]), *in_order, (boss_x, next(y for x, y in bosses if x == boss_x))]
                for (left_x, _), (right_x, right_y) in zip(markers, markers[1:]):
                    if right_x - left_x > checkpoint_max_distance:
                        issues.append(_issue(
                            data, "error",
                            f"Checkpoint aralığı {right_x - left_x} sütun; izin verilen en çok "
                            f"{checkpoint_max_distance}.", right_x, right_y, "checkpoint-gap"))
            else:
                x, y = bosses[0]
                issues.append(_issue(data, "warning", "S ile B arasında checkpoint yok.",
                                     x, y, "no-checkpoints"))

    for boss in bosses:
        _check_arena(data, boss, issues)


def _floor_runs(data: MapData, tuning: Tuning) -> list[tuple[int, int, int]]:
    runs = []
    by_y: dict[int, set[int]] = defaultdict(set)
    for y in range(data.height):
        for x in range(data.width):
            if is_standable(data, x, y, tuning):
                by_y[y].add(x)
    for y, standable_x in by_y.items():
        xs = sorted(standable_x)
        if not xs:
            continue
        start = previous = xs[0]
        for x in xs[1:]:
            if x != previous + 1:
                runs.append((y, start, previous))
                start = x
            previous = x
        runs.append((y, start, previous))
    return runs


def _check_design_rules(data: MapData, issues: list[Issue], gaps: list[dict], tuning: Tuning,
                        metrics: dict[str, float], starts: list[tuple[int, int]]) -> None:
    visual_height = metrics.get("visual_height", PLAYER_VISUAL_HEIGHT)
    view_width = metrics.get("view_width", VIEW_WIDTH)
    view_height = metrics.get("view_height", VIEW_HEIGHT)
    min_ceiling_error = tuning.capsule_height + PLAYER_CLEARANCE
    min_ceiling_warning = min_ceiling_error + MIN_CEILING_WARNING_CLEARANCE

    # Tavan ölçümü durulabilir zemin hücrelerinden yapılır; aynı platformda yalnız en düşük açıklık raporlanır.
    platform_clearance: dict[tuple[int, int, int], int] = {}
    platforms = _floor_runs(data, tuning)
    platform_by_cell = {(x, y): (y, left, right)
                        for y, left, right in platforms for x in range(left, right + 1)}
    nodes = [(x, y) for y in range(data.height) for x in range(data.width)
             if is_standable(data, x, y, tuning)]
    for x, y in nodes:
        # Gövdenin W içine girdiği veya W üstünde sahte duruş sayılan
        # konumlarda tavan ölçülmez. Baş üstündeki W ise gerçek tavandır.
        body_overlaps_breakable = any(
            data.cell(cell_x, cell_y) == "W"
            for cell_x, cell_y in _body_cells(x, y, tuning))
        if body_overlaps_breakable or data.cell(x, y - 1) == "W":
            continue
        clearance = 0
        while y + clearance < data.height and data.cell(x, y + clearance) not in SOLID:
            clearance += 1
        platform = platform_by_cell.get((x, y), (y, x, x))
        platform_clearance[platform] = min(clearance, platform_clearance.get(platform, clearance))
    for (y, x, _), clearance in platform_clearance.items():
        if clearance < min_ceiling_error:
            issues.append(_issue(data, "error", f"Tavan açıklığı {clearance} karo; en az {min_ceiling_error:g} olmalı ({tuning.capsule_height:g} karo collider + geçiş payı).",
                                 x, y, "MIN_CEILING"))
        elif clearance < min_ceiling_warning:
            issues.append(_issue(data, "warning", f"Tavan açıklığı {clearance} karo; {min_ceiling_warning:g} karo önerilir.",
                                 x, y, "MIN_CEILING"))

    peak, samples = _simulate_jump(tuning)
    landing = _time_at_descending_height(samples, 0.0)
    jump_range = (_horizontal_jump_distance(tuning, landing) * JUMP_RANGE_SAFETY
                  if landing is not None else 0.0)
    runs = platforms
    for y, left, right in runs:
        following = [run for run in runs if run[0] == y and run[1] > right + 1]
        if following:
            _, next_left, next_right = min(following, key=lambda run: run[1])
        else:
            # Katı bir iniş platformu tavan/engel yüzünden durulamaz olsa da boşluğu raporla.
            blocked_targets = [x for x in range(right + 2, data.width)
                               if data.cell(x, y - 1) in SOLID]
            if not blocked_targets:
                continue
            next_left = min(blocked_targets)
            next_right = next_left
        gap_width = next_left - right - 1
        if gap_width <= 0:
            continue
        source = (right, y)
        target_exists = any(x == next_left or x == next_left + 1 for x, _ in nodes)
        if target_exists and gap_width <= jump_range:
            classification = "zıplama"
        elif target_exists and gap_width <= tuning.effective_hook_range:
            classification = "kanca gerekir"
        else:
            classification = "geçilemez"
        gap = {"x_start": right + 1, "x_end": next_left - 1, "y": y,
               "width": gap_width, "classification": classification,
               "target_exists": target_exists,
               "region": f"x={(right + 1) // int(VIEW_WIDTH) * int(VIEW_WIDTH)}-"
                         f"{(right + 1) // int(VIEW_WIDTH) * int(VIEW_WIDTH) + int(VIEW_WIDTH) - 1}"}
        gaps.append(gap)
        if classification == "geçilemez" and not target_exists:
            issues.append(_issue(data, "error", f"x={right + 1}-{next_left - 1} zemin boşluğu geçilemez; iniş hedefi yok.",
                                 right + 1, y, "GAP_CLASS"))
        elif classification == "geçilemez":
            issues.append(_issue(data, "warning", f"x={right + 1}-{next_left - 1} zemin boşluğu hareket menzilini aşıyor.",
                                 right + 1, y, "GAP_CLASS"))
        if classification == "kanca gerekir":
            origin = (right + 0.5, y + tuning.capsule_height / 2.0)
            anchors = [(ax, ay) for ay in range(data.height) for ax in range(data.width)
                       if ax >= right + 1 and data.cell(ax, ay) in HOOKABLE]
            visible = any(
                math.dist(origin, (ax + 0.5, ay + 0.5)) <= tuning.effective_hook_range and
                abs(ax + 0.5 - origin[0]) <= view_width / 2 and
                abs(ay + 0.5 - origin[1]) <= view_height / 2 and
                hook_line_of_sight(data, origin, (ax, ay)) for ax, ay in anchors)
            gap["hook_target_visible"] = visible
            if not visible:
                issues.append(_issue(data, "error", f"Kanca geçişi x={right + 1}-{next_left - 1} için görüş alanında erişilebilir kancalanabilir yüzey yok.",
                                     right, y, "HOOK_TARGET_VISIBLE"))

    if starts:
        sx, sy = starts[0]
        center = (sx + 0.5, sy + visual_height / 2.0)
        left, right = center[0] - view_width / 2, center[0] + view_width / 2
        bottom, top = center[1] - view_height / 2, center[1] + view_height / 2
        total = max(1.0, view_width * view_height)
        solid_count = sum(1 for y in range(data.height) for x in range(data.width)
                          if left <= x + 0.5 < right and bottom <= y + 0.5 < top and
                          data.cell(x, y) in SOLID)
        ratio = solid_count / total
        if ratio > SPAWN_SOLID_RATIO_WARNING:
            issues.append(_issue(data, "warning", f"Doğuş görüş alanındaki katı karo oranı %{ratio * 100:.1f}; sınır %{SPAWN_SOLID_RATIO_WARNING * 100:g}.",
                                 sx, sy, "SPAWN_FRAMING"))
        for digit in "123456789":
            for x, y in data.positions(digit):
                if math.dist((sx + 0.5, sy), (x + 0.5, y)) < SIGN_SPAWN_DISTANCE_WARNING:
                    issues.append(_issue(data, "warning", f"Tabela ({x},{y}) doğuş noktasına {SIGN_SPAWN_DISTANCE_WARNING:g} karodan yakın.",
                                         x, y, "SIGN_OVERLAP"))


def lint_text(text: str, tuning: Tuning, checkpoint_max_distance: int = 60,
              metrics: dict[str, float] | None = None, profile_name: str = "default",
              deep_mode: bool = False) -> LintResult:
    data = parse_map(text)
    issues = list(data.issues)
    _check_structure(data, issues, checkpoint_max_distance)
    result = LintResult(data, tuning, issues, profile_name=profile_name,
                        metrics=metrics or {}, deep_mode=deep_mode)
    profile_mode = metrics is not None
    if profile_mode:
        _check_design_rules(data, result.issues, result.gaps, tuning, result.metrics,
                            data.positions("S"))
    peak, jump_samples = _simulate_jump(tuning, profile_mode)
    result.jump_peak = peak

    starts = data.positions("S")
    exits = data.positions("E")
    if len(starts) != 1:
        return result

    graph, nodes = _make_graph(data, tuning, profile_mode, defer_air_hooks=True,
                               air_hooks_enabled=deep_mode)
    start = starts[0]
    if start not in nodes:
        result.issues.append(_issue(data, "error", "S konumu durulabilir değil; erişim hesabı başlatılamadı.",
                                    start[0], start[1], "start-unstandable"))
        return result

    distances = {start: 0}
    previous: dict[tuple[int, int], tuple[tuple[int, int], Edge]] = {}
    queue = deque([start])
    expanded_air_hooks: set[tuple[int, int]] = set()
    anchors = tuple((x, y) for y in range(data.height) for x in range(data.width)
                    if data.cell(x, y) in HOOKABLE)
    while queue:
        current = queue.popleft()
        if deep_mode and current not in expanded_air_hooks:
            expanded_air_hooks.add(current)
            graph[current].extend(_air_hook_edges(data, current, nodes, anchors, tuning))
        for edge in graph.get(current, ()):
            if edge.destination in distances:
                continue
            distances[edge.destination] = distances[current] + 1
            previous[edge.destination] = (current, edge)
            queue.append(edge.destination)
    result.reachable = set(distances)

    reachable_exits = [exit_cell for exit_cell in exits if exit_cell in distances]
    result.exit_reachable = bool(reachable_exits)
    if reachable_exits:
        target = min(reachable_exits, key=lambda point: distances[point])
        path = [target]
        while path[-1] != start:
            path.append(previous[path[-1]][0])
        result.path = list(reversed(path))
        required_breaks: set[tuple[int, int]] = set()
        for node in result.path:
            for cell_x, cell_y in _body_cells(node[0], node[1], tuning):
                if data.cell(cell_x, cell_y) == "W":
                    required_breaks.add((cell_x, cell_y))
        for index in range(len(result.path) - 1):
            edge = previous[result.path[index + 1]][1]
            required_breaks.update(edge.breakables)
        if required_breaks:
            wx, wy = min(required_breaks, key=lambda point: (point[1], point[0]))
            result.issues.append(_issue(
                data, "warning",
                f"S-E zorunlu yol {len(required_breaks)} kırılabilir W hücresinden geçiyor; "
                "ilerlemek için kılıçla kırılmalı.", wx, wy, "required-breakable-wall"))
    else:
        if exits:
            exit_x, exit_y = exits[0]
            result.issues.append(_issue(data, "error", "S'den hiçbir E hücresine durulabilir yol bulunamadı.",
                                        exit_x, exit_y, "exit-unreachable"))
        unreachable_nodes = sorted(nodes - result.reachable, key=lambda point: (point[1], point[0]))
        if unreachable_nodes:
            result.first_unreachable = unreachable_nodes[0]
            ux, uy = result.first_unreachable
            component = {result.first_unreachable}
            frontier = [result.first_unreachable]
            while frontier:
                current = frontier.pop()
                for edge in graph.get(current, ()):
                    if edge.destination not in result.reachable and edge.destination not in component:
                        component.add(edge.destination)
                        frontier.append(edge.destination)
            result.issues.append(_issue(
                data, "warning",
                f"İlk erişilemeyen durulabilir bölge ({ux},{uy}); bu yöndeki bileşende "
                f"{len(component)} hücre var.", ux, uy, "unreachable-region"))

    if distances:
        farthest = max(distances, key=lambda point: (distances[point], point[1], point[0]))
        result.farthest_reached = farthest
        fx, fy = farthest
        result.issues.append(_issue(data, "warning",
                                   f"En uzak erişilen hücre ({fx},{fy}), S'den {distances[farthest]} geçiş.",
                                   fx, fy, "farthest-reached"))
    return result


def ascii_map(result: LintResult) -> str:
    data = result.map_data
    output = []
    for row_index, row in enumerate(data.rows):
        y = data.height - 1 - row_index
        chars = list(row.ljust(data.width))
        for x in range(data.width):
            if (x, y) not in result.reachable:
                continue
            if chars[x] in EMPTY:
                chars[x] = "@"
        output.append("".join(chars).rstrip())
    return "\n".join(output)


def _plain_output(path: Path, result: LintResult, show_ascii: bool,
                  extended: bool = True) -> None:
    if not extended:
        for issue in result.issues:
            label = "HATA" if issue.severity == "error" else "UYARI"
            print(f"{label}: {path}:{issue.line}:{issue.column}: {issue.message}")
        if not result.issues:
            print(f"OK: {path}: yapısal kontroller ve S-E erişimi başarılı.")
        print(f"Özet: {len(result.errors)} hata, {len(result.warnings)} uyarı; "
              f"harita {result.map_data.width}x{result.map_data.height}; "
              f"zıplama tepesi {result.jump_peak:.3f} karo "
              f"(ızgara sınırı {math.floor(result.jump_peak + EPSILON)} karo); "
              f"kanca menzili {result.tuning.effective_hook_range:.3f} karo.")
        if show_ascii:
            print("ASCII erişim görünümü (@ erişilen boş durma hücresi, S/C/E özgün kalır):")
            print(ascii_map(result))
        return
    by_region: dict[str, list[Issue]] = defaultdict(list)
    for issue in result.issues:
        by_region[issue.region or "x=0-29"].append(issue)
    for region in sorted(by_region):
        print(f"Bölge {region}:")
        for issue in by_region[region]:
            label = "HATA" if issue.severity == "error" else "UYARI"
            print(f"  {label} [{issue.code}]: {path}:{issue.line}:{issue.column}: {issue.message}")
    if not result.issues:
        print(f"OK: {path}: yapısal kontroller ve S-E erişimi başarılı.")
    print(f"Profil: {result.profile_name}")
    print(f"Mod: {'deep' if result.deep_mode else 'hızlı'}")
    if not result.deep_mode:
        print("Not: havada kanca hesaba katılmadı: geçilemez denen yer --deep ile geçilebilir olabilir.")
    print(f"Özet: {len(result.errors)} hata, {len(result.warnings)} uyarı; "
          f"harita {result.map_data.width}x{result.map_data.height}; "
          f"zıplama tepesi {result.jump_peak:.3f} karo "
          f"(ızgara sınırı {math.floor(result.jump_peak + EPSILON)} karo); "
          f"kanca menzili {result.tuning.effective_hook_range:.3f} karo.")
    print(f"Çıkışa erişim: {'evet' if result.exit_reachable else 'hayır'}; "
          f"erişilebilir durulabilir hücre: {len(result.reachable)}.")
    if result.first_unreachable is None:
        print("İlk kopuş noktası: yok (erişilemeyen durulabilir bölge kaydedilmedi).")
    else:
        x, y = result.first_unreachable
        reason = next((issue.message for issue in result.issues
                       if issue.code == "unreachable-region"),
                      "erişilemeyen durulabilir bölge")
        print(f"İlk kopuş noktası: ({x},{y}); sebep: {reason}")
    if result.gaps:
        gap_regions: dict[str, list[str]] = defaultdict(list)
        for gap in result.gaps:
            gap_regions[gap["region"]].append(
                f"x={gap['x_start']}-{gap['x_end']} {gap['classification']}")
        print("Boşluk sınıfları:")
        for region, labels in sorted(gap_regions.items()):
            print(f"  {region}: {', '.join(labels)}")
    else:
        print("Boşluk sınıfları: zemin boşluğu yok")
    if show_ascii:
        print("ASCII erişim görünümü (@ erişilen boş durma hücresi, S/C/E özgün kalır):")
        print(ascii_map(result))


def _json_output(path: Path, result: LintResult, show_ascii: bool,
                 extended: bool = True) -> None:
    def old_issue(issue: Issue) -> dict:
        return {key: getattr(issue, key)
                for key in ("severity", "message", "line", "column", "code")}

    if not extended:
        payload = {
            "path": str(path),
            "dimensions": {"width": result.map_data.width, "height": result.map_data.height},
            "exit_reachable": result.exit_reachable,
            "jump_peak_tiles": result.jump_peak,
            "integer_jump_height_tiles": math.floor(result.jump_peak + EPSILON),
            "effective_hook_range": result.tuning.effective_hook_range,
            "reachable_cells": len(result.reachable),
            "first_unreachable": result.first_unreachable,
            "farthest_reached": result.farthest_reached,
            "errors": [old_issue(issue) for issue in result.errors],
            "warnings": [old_issue(issue) for issue in result.warnings],
        }
        if show_ascii:
            payload["ascii"] = ascii_map(result)
        print(json.dumps(payload, ensure_ascii=False, indent=2))
        return
    regions: dict[str, list[dict]] = defaultdict(list)
    for issue in result.issues:
        regions[issue.region or "x=0-29"].append(asdict(issue))
    payload = {
        "path": str(path),
        "profile": result.profile_name,
        "mode": "deep" if result.deep_mode else "hızlı",
        "air_hook_note": (None if result.deep_mode else
                          "Havada kanca hesaba katılmadı: geçilemez denen yer --deep ile geçilebilir olabilir."),
        "dimensions": {"width": result.map_data.width, "height": result.map_data.height},
        "exit_reachable": result.exit_reachable,
        "jump_peak_tiles": result.jump_peak,
        "integer_jump_height_tiles": math.floor(result.jump_peak + EPSILON),
        "effective_hook_range": result.tuning.effective_hook_range,
        "gaps": result.gaps,
        "regions": dict(sorted(regions.items())),
        "reachable_cells": len(result.reachable),
        "first_unreachable": result.first_unreachable,
        "farthest_reached": result.farthest_reached,
        "errors": [asdict(issue) for issue in result.errors],
        "warnings": [asdict(issue) for issue in result.warnings],
    }
    if show_ascii:
        payload["ascii"] = ascii_map(result)
    print(json.dumps(payload, ensure_ascii=False, indent=2))


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Metin bölüm haritası yapısını ve erişimini denetler.")
    parser.add_argument("map", type=Path, nargs="?", help="Denetlenecek .txt haritası")
    parser.add_argument("--profile", type=Path, help="JSON hareket profili (tools/level_metrics/<ad>.json)")
    parser.add_argument("--deep", action="store_true",
                        help="Havada kanca dalını da simüle et (yavaş)")
    parser.add_argument("--metrics", action="store_true",
                        help="Yeni tasarım ölçü kurallarını varsayılan hareket ayarlarıyla da çalıştır")
    parser.add_argument("--emit-profiles", action="store_true", help="MovementProfiles asset'lerinden JSON profilleri üret")
    parser.add_argument("--metrics-table", action="store_true",
                        help="Hareket profilinden bölüm ölçü tablosu üret")
    parser.add_argument("--json", action="store_true", help="Tanılamaları JSON olarak yaz")
    parser.add_argument("--ascii", action="store_true", help="Erişilen durulabilir hücreleri haritada işaretle")
    parser.add_argument("--repo", type=Path, default=Path(__file__).resolve().parents[1],
                        help="Proje kökü (varsayılan: araç dosyasının iki üst klasörü)")
    parser.add_argument("--tuning-dir", type=Path,
                        help="Hareket ve kanca tuning asset klasörü")
    parser.add_argument("--checkpoint-max-distance", "--max-checkpoint-gap", type=int, default=60,
                        help="Checkpoint arası yatay sütun sınırı (varsayılan: 60)")
    args = parser.parse_args(argv)

    if args.emit_profiles:
        try:
            written = emit_profiles(args.repo, args.tuning_dir or args.repo / "Assets" / "_Project" / "Data" / "Tuning",
                                    args.repo / "tools" / "level_metrics")
            for path in written:
                print(path)
            return 0
        except (OSError, UnicodeError, ValueError) as error:
            print(f"HATA: {error}", file=sys.stderr)
            return 1
    if args.metrics_table:
        tuning = (read_profile(args.profile)[0] if args.profile else read_tuning(args.repo))
        print(metrics_table(tuning))
        return 0
    if args.map is None:
        parser.error("map gerekli (veya --emit-profiles kullanın)")

    try:
        metrics = None
        profile_name = "default"
        if args.profile:
            tuning, metrics, profile_name = read_profile(args.profile)
        else:
            tuning = read_tuning(args.repo, args.tuning_dir)
            if args.metrics:
                metrics = _read_studio_metrics(args.repo)
                metrics["collider_height"] = tuning.capsule_height
                profile_name = "default+metrics"
        text = args.map.read_text(encoding="utf-8")
        result = lint_text(text, tuning, args.checkpoint_max_distance, metrics, profile_name,
                           args.deep)
    except (OSError, UnicodeError, ValueError) as error:
        if args.json:
            print(json.dumps({"error": str(error)}, ensure_ascii=False, indent=2))
        else:
            print(f"HATA: {error}", file=sys.stderr)
        return 1

    if args.json:
        _json_output(args.map, result, args.ascii, metrics is not None)
    else:
        _plain_output(args.map, result, args.ascii, metrics is not None)
    return 1 if result.errors else 0


if __name__ == "__main__":
    raise SystemExit(main())
