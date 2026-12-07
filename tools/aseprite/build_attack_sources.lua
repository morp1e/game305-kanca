-- Build editable body-only 96x128 Aseprite clips from delivered strips.
-- build_attacks.py adds native slice chunks after this script saves the file.
local source = app.params.source
local output = app.params.output
local clip = app.params.clip
if not source or not output or not clip then error("source/output/clip parameters are required") end

local input = Image{ fromFile=source }
local frames = input.width // 96
if input.width % 96 ~= 0 or input.height ~= 96 then error("expected a 96px-wide cell strip") end
local sprite = Sprite(96, 128, ColorMode.RGB)
local body = sprite.layers[1]
body.name = "body"
body.isEditable = false

for i=1,frames do
  local frame = i == 1 and sprite.frames[1] or sprite:newEmptyFrame(i)
  frame.duration = 0.083
  local cell = Image(input, Rectangle((i-1)*96, 0, 96, 96))
  if not cell then error("could not crop body frame " .. i) end
  sprite:newCel(body, frame, cell, Point(0,0))
end
local tag = sprite:newTag(1, frames); tag.name = clip; tag.aniDir = AniDir.FORWARD; tag.repeats = 1
sprite:saveCopyAs(output)
