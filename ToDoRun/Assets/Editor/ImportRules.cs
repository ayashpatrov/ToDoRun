using UnityEditor;
using UnityEngine;

namespace ToDoRun.EditorTools
{
    /// <summary>
    /// Правила импорта: вся графика из папок Art — пиксельные спрайты 16 px/клетка без сглаживания.
    /// Точка опоры и 9-slice задаются префиксом имени файла.
    /// </summary>
    public class ImportRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(path);

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.spritePixelsPerUnit = 16;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            // иконки уведомлений Android: пакет уведомлений читает пиксели при сборке
            if (name.StartsWith("notif_") || name == "icon_app") ti.isReadable = true;

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spriteBorder = Vector4.zero;

            Vector2 pivot = new Vector2(0.5f, 0.5f);
            if (name.StartsWith("char_") || name.StartsWith("deco_")) pivot = new Vector2(0.5f, 0f);
            else if (name.StartsWith("blk_")) { pivot = Vector2.zero; s.spriteBorder = new Vector4(4, 4, 4, 4); }
            else if (name.StartsWith("tile_")) pivot = Vector2.zero;
            else if (name == "ui_panel" || name.StartsWith("ui_button")) s.spriteBorder = new Vector4(4, 4, 4, 4);
            else if (name == "ui_tomb") s.spriteBorder = new Vector4(12, 6, 12, 14); // слева, снизу, справа, сверху (полукруглый верх)
            else if (name == "ui_bar_bg") s.spriteBorder = new Vector4(2, 2, 2, 2);
            s.spritePivot = pivot;
            ti.SetTextureSettings(s);
        }

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            var st = ai.defaultSampleSettings;
            bool music = System.IO.Path.GetFileName(path).StartsWith("music");
            st.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            st.compressionFormat = AudioCompressionFormat.Vorbis;
            st.quality = music ? 0.6f : 0.8f;
            ai.defaultSampleSettings = st;
        }
    }
}
