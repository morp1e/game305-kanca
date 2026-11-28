using System.IO;
using Game.Atmosphere;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Atmosphere
{
    public sealed class AtmosphereJsonTests
    {
        [Test]
        public void TryParse_ArtDirectorChurchAtmosphere_ReadsAnchorsAndVerticalParallax()
        {
            string json = File.ReadAllText("Assets/_Project/Data/Levels/Themes/church.atmosphere.json");

            Assert.That(AtmosphereJson.TryParse(json, out AtmosphereDefinition definition, out string error), Is.True, error);
            Assert.That(definition.layers, Has.Length.EqualTo(3));
            Assert.That(definition.layers[0].anchor, Is.EqualTo("viewBottom"));
            Assert.That(definition.layers[0].hasParallaxY, Is.True);
            Assert.That(definition.layers[0].parallaxY, Is.EqualTo(1f));
            Assert.That(definition.layers[1].anchor, Is.EqualTo("world"));
            Assert.That(definition.layers[1].hasParallaxY, Is.True);
            Assert.That(definition.layers[1].parallaxY, Is.EqualTo(0f));
            Assert.That(definition.regions, Has.Length.EqualTo(3));
            Assert.That(definition.regions[0].id, Is.EqualTo("crypt"));
            Assert.That(definition.regions[1].layers[0].hasParallaxY, Is.True);
            Assert.That(definition.regions[2].layers[0].anchor, Is.EqualTo("viewBottom"));
        }

        [Test]
        public void TryParse_ReadsThemeAndColor()
        {
            const string json = "{\"id\":\"church\",\"ambientColor\":\"#202840\",\"ambientIntensity\":0.35,\"layers\":[{\"path\":\"Assets/bg.png\",\"ppu\":16,\"parallax\":0.1,\"y\":0,\"sortingOrder\":-100,\"tileX\":true,\"tint\":\"#6E6F95\"}],\"torch\":{\"sprite\":\"Assets/frames\",\"fps\":10,\"color\":\"#FF9944\",\"radius\":5}}";

            bool parsed = AtmosphereJson.TryParse(json, out AtmosphereDefinition definition, out string error);

            Assert.That(parsed, Is.True, error);
            Assert.That(definition.id, Is.EqualTo("church"));
            Assert.That(definition.layers, Has.Length.EqualTo(1));
            Assert.That(definition.layers[0].sortingOrder, Is.EqualTo(-100));
            Assert.That(definition.layers[0].tint, Is.EqualTo("#6E6F95"));
            Assert.That(AtmosphereJson.TryParseColor(definition.torch.color, out Color color), Is.True);
            Assert.That(color.r, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void TryParse_RejectsMissingIdAndInvalidAmbientColor()
        {
            Assert.That(AtmosphereJson.TryParse("{\"ambientColor\":\"#FFFFFF\"}", out _, out _), Is.False);
            Assert.That(AtmosphereJson.TryParse("{\"id\":\"crypt\",\"ambientColor\":\"bad\"}", out _, out _), Is.False);
        }

        [Test]
        public void TryParse_IgnoresUnknownFieldsAndTracksOptionalVerticalParallax()
        {
            const string json = "{\"id\":\"church\",\"ambientColor\":\"#202840\",\"ambientIntensity\":0.35,\"decor\":{\"stamps\":[{\"name\":\"ornament\"}]},\"futureField\":true,\"layers\":[{\"path\":\"Assets/far.png\",\"parallax\":0.9,\"parallaxY\":0},{\"path\":\"Assets/mid.png\",\"parallax\":0.65,\"futureLayerField\":\"ignored\"},{\"path\":\"Assets/near.png\",\"parallax\":0.3,\"extension\":{\"parallaxY\":1}}]}";

            bool parsed = AtmosphereJson.TryParse(json, out AtmosphereDefinition definition, out string error);

            Assert.That(parsed, Is.True, error);
            Assert.That(definition.layers, Has.Length.EqualTo(3));
            Assert.That(definition.layers[0].hasParallaxY, Is.True);
            Assert.That(definition.layers[0].parallaxY, Is.EqualTo(0f));
            Assert.That(definition.layers[1].hasParallaxY, Is.False);
            Assert.That(definition.layers[2].hasParallaxY, Is.False);
            Assert.That(definition.layers[0].tint, Is.EqualTo("#FFFFFF"));
        }
        [Test]
        public void TryParse_DefaultsAnchorToWorldAndReadsVerticalTiling()
        {
            const string json = "{\"id\":\"church\",\"ambientColor\":\"#202840\",\"layers\":[{\"path\":\"Assets/base.png\"},{\"path\":\"Assets/mid.png\",\"anchor\":\"viewBottom\",\"tileY\":true}]}";

            Assert.That(AtmosphereJson.TryParse(json, out AtmosphereDefinition definition, out string error), Is.True, error);
            Assert.That(definition.layers[0].anchor, Is.EqualTo("world"));
            Assert.That(definition.layers[0].tileY, Is.False);
            Assert.That(definition.layers[1].anchor, Is.EqualTo("viewBottom"));
            Assert.That(definition.layers[1].tileY, Is.True);
        }

        [Test]
        public void TryParse_RejectsInvalidRegionBoundsAndFadeWidth()
        {
            const string invalidBounds = "{\"id\":\"church\",\"ambientColor\":\"#202840\",\"regions\":[{\"id\":\"crypt\",\"startX\":10,\"endX\":10,\"fadeWidth\":2}]}";
            const string invalidFade = "{\"id\":\"church\",\"ambientColor\":\"#202840\",\"regions\":[{\"id\":\"crypt\",\"startX\":10,\"endX\":20,\"fadeWidth\":-1}]}";

            Assert.That(AtmosphereJson.TryParse(invalidBounds, out _, out _), Is.False);
            Assert.That(AtmosphereJson.TryParse(invalidFade, out _, out _), Is.False);
        }

        [Test]
        public void RegionBlend_CalculatesSmoothSpatialTransitions()
        {
            Assert.That(AtmosphereRegionBlend.CalculateWeight(90f, 100f, 200f, 10f), Is.EqualTo(0f));
            Assert.That(AtmosphereRegionBlend.CalculateWeight(100f, 100f, 200f, 10f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(AtmosphereRegionBlend.CalculateWeight(150f, 100f, 200f, 10f), Is.EqualTo(1f));
            Assert.That(AtmosphereRegionBlend.CalculateWeight(200f, 100f, 200f, 10f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(AtmosphereRegionBlend.CalculateWeight(210f, 100f, 200f, 10f), Is.EqualTo(0f));
        }

        [Test]
        public void RegionBlend_HidesSharedLayersInsideConfiguredRegions()
        {
            var regions = new[]
            {
                new AtmosphereRegionDefinition { startX = 100f, endX = 150f, fadeWidth = 10f },
                new AtmosphereRegionDefinition { startX = 150f, endX = 200f, fadeWidth = 10f }
            };

            Assert.That(AtmosphereRegionBlend.CalculateOutsideRegionsWeight(90f, regions), Is.EqualTo(1f));
            Assert.That(AtmosphereRegionBlend.CalculateOutsideRegionsWeight(125f, regions), Is.EqualTo(0f));
            Assert.That(AtmosphereRegionBlend.CalculateOutsideRegionsWeight(150f, regions), Is.EqualTo(0f));
            Assert.That(AtmosphereRegionBlend.CalculateOutsideRegionsWeight(210f, regions), Is.EqualTo(1f));
        }
    }
}
