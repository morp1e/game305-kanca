# Proje düzeni

Unity proje içeriği `Assets/_Project` altında; lisanslı/vendor içerik `Assets/ThirdParty` altında tutulur.

```text
Assets/
  _Project/
    Art/{Characters,Enemies,Environment,Props,Tiles,UI,VFX,_Source}
    Audio/{Ambience,Music,SFX}
    Data/{Bosses,Combat,Enemies,Levels,Tuning,UI,Visual}
    Prefabs/{Bosses,Enemies,Environment,Player,UI}
    Scenes/{Levels,Menus,Sandbox}
    Scripts/{Runtime,Editor}
    Settings/{Presets,RenderPipeline}
    Tests/{EditMode,PlayMode}
    Resources/                 # gerekli runtime yüklemeleri dışında sınırlı kullan
  ThirdParty/{GothicVania,Kenney_PixelPlatformer}
```

## Adlandırma

İlk taraf klasörleri ve asset adları İngilizce, ASCII ve PascalCase olur. `v2`, `temp` gibi üretim dosyasına yapışmış sürüm/geçici etiketleri kullanılmaz; korunması gereken kaynaklar `Art/_Source` altına alınır. Oyun içi metinler Türkçe kalır. Asset taşıma ve yeniden adlandırmaları Unity `AssetDatabase` üzerinden yapılır; yol sabitleri, `Resources.Load`, build sahneleri ve editör araçları aynı değişiklikte güncellenir.

## Sahne hiyerarşisi

Üretim sahnelerinde aynı işlev başlıkları kullanılır:

```text
_Managers
_Environment
_Gameplay
  Player
  Enemies
  Bosses
  Triggers
  Checkpoints
_UI
_Lighting
_Camera
_Debug
```

`Level_01` başlıklarını `LevelBuilder` üretir. `Title` ve `End` sahnelerini `UiFactory` aynı başlıklarla üretir. Taşıma sırasında dünya transformları korunur.

## Editör menüleri

Proje araçlarının tümü `Tools/Necrosword` altındadır:

- `Setup`: proje ve editör kurulumu
- `Content`: prefab, görsel, veri ve sahne içeriği üretimi
- `Build`: platform build komutları
- `QA`: test ve çekim araçları
- `Tuning`: ayar panelleri ve tuning araçları
