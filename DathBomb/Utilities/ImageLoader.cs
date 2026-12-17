using System;
using System.Collections.Concurrent;
using System.IO;
using UnityEngine;
using Zenject;

namespace DathBomb.Utilities
{
    public class ImageLoader : MonoBehaviour, IInitializable
    {
        private static readonly string _dirPath = Path.Combine(Environment.CurrentDirectory, "UserData", "DathBomb");
        private static readonly string _imageDirPath = Path.Combine(_dirPath, "Images");
        public ConcurrentDictionary<string, Sprite> Images { get; } = new ConcurrentDictionary<string, Sprite>();

        private void OnDestroy()
        {
            this.Images.Clear();
        }

        public void Initialize()
        {
            this.Images.Clear();
            if (!Directory.Exists(_imageDirPath))
            {
                _ = Directory.CreateDirectory(_imageDirPath);
            }
            foreach (var imagePath in Directory.EnumerateFiles(_imageDirPath, "*.png", SearchOption.TopDirectoryOnly))
            {
                var datas = File.ReadAllBytes(imagePath);
                var createdSprite = SongCore.Utilities.Utils.LoadSpriteRaw(datas);
                _ = this.Images.TryAdd(Path.GetFileName(imagePath), createdSprite);
            }
        }
    }
}
