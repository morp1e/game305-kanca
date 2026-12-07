-- Build editable 96x96 Aseprite clips from the delivered PNG strips.
-- Parameters are supplied by build_attacks.py via --script-param.
local source = app.params.source
local output = app.params.output
local seed = app.params.seed
local clip = app.params.clip
if not source or not output or not seed or not clip then error("source/output/seed/clip parameters are required") end

local input = Image{ fromFile=source }
local configFile = io.open(seed, "r")
if not configFile then error("cannot open seed JSON: " .. seed) end
local config = json.decode(configFile:read("*a")); configFile:close()
local frames = config.frameCount
-- Keep the authored 96px body cel untouched and leave room below the documented y=96 pivot
-- for rotated hitboxes whose existing capsule geometry extends past the body-frame edge.
local sprite = Sprite(96, 128, ColorMode.RGB)
local body = sprite.layers[1]
body.name = "body"
body.isEditable = false
local hitbox = sprite:newLayer()
hitbox.name = "hitbox"
hitbox.opacity = 128
local overlay = app.pixelColor.rgba(255, 0, 0, 255)

for i=1,frames do
  local frame = i == 1 and sprite.frames[1] or sprite:newEmptyFrame(i)
  frame.duration = 0.083
  local cell = Image(input, Rectangle((i-1)*96, 0, 96, 96))
  if not cell then error("could not crop body frame " .. i) end
  sprite:newCel(body, frame, cell, Point(0,0))
  local mask = Image(96, 128, ColorMode.RGB)
  local boxes = config.frames[i].boxes
  for _,box in ipairs(boxes) do
    -- Rasterize a filled rotated capsule centered in source pixel coordinates.
    local angle = math.rad(box.angle)
    local c, s = math.cos(angle), math.sin(angle)
    local half = math.max(0, box.width/2 - box.height/2)
    local r = box.height/2
    local cx = 48 + box.offsetX
    local cy = 96 - box.offsetY
    for y=0,127 do for x=0,95 do
      local dx, dy = x+0.5-cx, y+0.5-cy
      local lx, ly = dx*c + dy*s, -dx*s + dy*c
      local px = math.max(-half, math.min(half, lx))
      if (lx-px)^2 + ly^2 <= r*r then mask:drawPixel(x, y, overlay) end
    end end
  end
  if #boxes > 0 then sprite:newCel(hitbox, frame, mask, Point(0,0)) end
end
local tag = sprite:newTag(1, frames); tag.name = clip; tag.aniDir = AniDir.FORWARD; tag.repeats = 1
sprite:saveCopyAs(output)
