local input = app.params.input
local output = app.params.output
if not input or not output then error("input/output parameters are required") end
local sprite = app.open(input)
if not sprite then error("cannot open Aseprite source: " .. input) end
local found = false
for _, layer in ipairs(sprite.layers) do
  if layer.name == "body" then layer.isVisible = false end
  if layer.name == "hitbox" then layer.isVisible = true; found = true end
end
if not found then error("hitbox layer is missing: " .. input) end
sprite:saveCopyAs(output)
