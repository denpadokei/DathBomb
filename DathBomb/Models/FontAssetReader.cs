using BeatSaberMarkupLanguage;
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace DathBomb.Models
{
    public class FontAssetReader : MonoBehaviour
    {
        private static readonly string FontAssetPath = Path.Combine(Environment.CurrentDirectory, "UserData", "DathBombFontAssets");
        private static readonly string MainFontPath = Path.Combine(FontAssetPath, "Main");

        private static Shader _tmpNoGlowFontShader;
        public static Shader TMPNoGlowFontShader
        {
            get
            {
                if (_tmpNoGlowFontShader == null) {
                    var mainTextFont = BeatSaberUI.MainTextFont;
                    if (mainTextFont != null && mainTextFont.material != null) {
                        _tmpNoGlowFontShader = mainTextFont.material.shader;
                    }
                }
                return _tmpNoGlowFontShader;
            }
        }

        /// <summary>
        /// The BSML material used as the reference when rebuilding a font's material.
        /// Mirrors BSML's flat UI font material (a copy of the game's main UI font material with CURVED disabled).
        /// </summary>
        public static Material ReferenceFontMaterial
        {
            get
            {
                if (BeatSaberUI.MainFlatUIFontMaterial != null) {
                    return BeatSaberUI.MainFlatUIFontMaterial;
                }
                if (BeatSaberUI.MainUIFontMaterial != null) {
                    return BeatSaberUI.MainUIFontMaterial;
                }
                var mainTextFont = BeatSaberUI.MainTextFont;
                return mainTextFont != null ? mainTextFont.material : null;
            }
        }

        private static readonly FieldInfo s_atlasTextureField = typeof(TMP_FontAsset).GetField("m_AtlasTexture", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        public bool IsInitialized { get; private set; } = false;

        private TMP_FontAsset _mainFont = null;

        public TMP_FontAsset MainFont
        {
            get
            {
                var font = this._mainFont;
                if (font == null) {
                    return null;
                }
                if (font.material == null) {
                    if (!TryNormalizeFontAsset(font)) {
                        return null;
                    }
                }
                _ = ApplyNoGlowShader(font);
                return font.material != null && font.material.shader != null ? font : null;
            }
            private set => this._mainFont = value;
        }
        public void Awake()
        {
            _ = this.StartCoroutine(this.CreateChatFont());
        }

        public IEnumerator CreateChatFont()
        {
            this.IsInitialized = false;
            yield return new WaitWhile(() => TMPNoGlowFontShader == null || ReferenceFontMaterial == null);
            TMP_FontAsset asset = null;
            AssetBundle bundle = null;
            try {
                if (this._mainFont != null) {
                    Destroy(this._mainFont);
                    this._mainFont = null;
                }
                if (!Directory.Exists(MainFontPath)) {
                    _ = Directory.CreateDirectory(MainFontPath);
                }
                foreach (var filename in Directory.EnumerateFiles(MainFontPath, "*.assets", SearchOption.TopDirectoryOnly)) {
                    using (var fs = File.OpenRead(filename)) {
                        bundle = AssetBundle.LoadFromStream(fs);
                    }
                    if (bundle != null) {
                        break;
                    }
                }
                if (bundle != null) {
                    foreach (var bundleItem in bundle.GetAllAssetNames()) {
                        asset = bundle.LoadAsset<TMP_FontAsset>(Path.GetFileNameWithoutExtension(bundleItem));
                        if (asset == null) {
                            continue;
                        }
                        if (!TryNormalizeFontAsset(asset)) {
                            Logger.Error($"Font asset '{bundleItem}' could not be prepared (missing reference material or unusable atlas); skipping it.");
                            Destroy(asset);
                            asset = null;
                            continue;
                        }
                        this.MainFont = asset;
                        break;
                    }
                }
                if (this._mainFont == null) {
                    Logger.Error($"Could not load a usable main font from '{MainFontPath}'.");
                }
            }
            catch (Exception e) {
                Logger.Error(e);
            }
            finally {
                if (bundle != null) {
                    bundle.Unload(false);
                }
                this.IsInitialized = true;
            }
        }

        /// <summary>
        /// Applies the game's no-glow TMP shader to the font material when available.
        /// </summary>
        public static bool ApplyNoGlowShader(TMP_FontAsset font)
        {
            if (font == null) {
                return false;
            }
            var material = font.material;
            var shader = TMPNoGlowFontShader;
            if (material == null || shader == null) {
                return false;
            }
            if (material.shader != shader) {
                material.shader = shader;
            }
            return true;
        }

        /// <summary>
        /// Rebuilds a font asset's material and copies its atlas textures so they are independent of
        /// the source asset bundle lifetime. Follows BSML's <c>BeatSaberUI.CopyFontAsset</c> /
        /// <c>CopyTextures</c> / <c>CopyTexture</c> implementation.
        /// </summary>
        public static bool TryNormalizeFontAsset(TMP_FontAsset font)
        {
            if (font == null) {
                return false;
            }
            if (s_atlasTextureField == null) {
                Logger.Error("Could not locate TMP_FontAsset.m_AtlasTexture; cannot rebuild font material.");
                return false;
            }
            var referenceMaterial = ReferenceFontMaterial;
            if (referenceMaterial == null || referenceMaterial.shader == null) {
                Logger.Notice($"BSML reference font material is unavailable; cannot rebuild material for font '{font.name}'.");
                return false;
            }

            var originalTextures = font.atlasTextures;
            if (originalTextures == null || originalTextures.Length == 0) {
                var single = font.atlasTexture;
                originalTextures = single != null ? new[] { single } : null;
            }
            if (originalTextures == null || originalTextures.Length == 0) {
                Logger.Notice($"Font asset '{font.name}' has no atlas textures; cannot rebuild material.");
                return false;
            }

            var newTextures = new Texture2D[originalTextures.Length];
            var allTexturesValid = true;
            for (var i = 0; i < originalTextures.Length; i++) {
                var source = originalTextures[i];
                if (source == null || source.width <= 0 || source.height <= 0) {
                    allTexturesValid = false;
                    break;
                }
                try {
                    newTextures[i] = CopyTexture(source, $"{font.name} Atlas {i}");
                }
                catch (Exception e) {
                    Logger.Notice($"Failed to copy atlas texture {i} of font '{font.name}': {e.Message}");
                    allTexturesValid = false;
                    break;
                }
            }
            if (!allTexturesValid) {
                DestroyTextures(newTextures);
                Logger.Notice($"Font asset '{font.name}' has an unusable atlas texture; cannot rebuild material.");
                return false;
            }

            var originalAtlas = font.atlasTexture;
            var currentAtlasIndex = originalAtlas != null ? Array.IndexOf(originalTextures, originalAtlas) : 0;
            if (currentAtlasIndex < 0 || currentAtlasIndex >= newTextures.Length || newTextures[currentAtlasIndex] == null) {
                currentAtlasIndex = 0;
            }
            var newAtlas = newTextures[currentAtlasIndex];

            try {
                var material = new Material(referenceMaterial)
                {
                    name = font.name + " Atlas Material"
                };
                var shader = TMPNoGlowFontShader;
                if (shader != null && material.shader != shader) {
                    material.shader = shader;
                }
                material.SetTexture("_MainTex", newAtlas);
                font.atlasTextures = newTextures;
                s_atlasTextureField.SetValue(font, newAtlas);
                font.material = material;
            }
            catch (Exception e) {
                Logger.Notice($"Failed to rebuild material for font '{font.name}': {e.Message}");
                DestroyTextures(newTextures);
                return false;
            }

            try {
                font.ReadFontAssetDefinition();
            }
            catch (Exception e) {
                Logger.Notice($"ReadFontAssetDefinition failed for font '{font.name}': {e.Message}");
            }
            return true;
        }

        private static void DestroyTextures(Texture2D[] textures)
        {
            if (textures == null) {
                return;
            }
            foreach (var texture in textures) {
                if (texture != null) {
                    UnityEngine.Object.Destroy(texture);
                }
            }
        }

        private static Texture2D CopyTexture(Texture2D texture, string newName)
        {
            var shouldCopy = texture != null && texture.width > 0 && texture.height > 0;
            var newTexture = new Texture2D(
                shouldCopy ? texture.width : 1,
                shouldCopy ? texture.height : 1,
                texture != null ? texture.graphicsFormat : GraphicsFormat.R8G8B8A8_UNorm,
                texture != null ? texture.mipmapCount : 1,
                TextureCreationFlags.DontInitializePixels | TextureCreationFlags.DontUploadUponCreate)
            {
                name = newName
            };
            if (shouldCopy) {
                UnityEngine.Graphics.CopyTexture(texture, newTexture);
            }
            return newTexture;
        }
    }
}
