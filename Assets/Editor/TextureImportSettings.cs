using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnityGameMining.Editor
{
    /// <summary>
    /// 图片导入后处理：仅对 GameRes 路径下的图片生效
    /// - 设为 Sprite 模式
    /// - 取消 Mip Maps
    /// - MaxSize 设为大于图片尺寸的最小 2 的幂
    /// - 当前平台压缩格式设为 ASTC 6x6 Block
    /// </summary>
    public class TextureImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/GameRes/"))
                return;

            var importer = (TextureImporter)assetImporter;

            // 设为 Sprite（单图）
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;

            // 取消 Mip Maps
            importer.mipmapEnabled = false;

            // MaxSize 设为大于图片尺寸的最小 2 的幂
            if (TryReadImageSize(assetPath, out int width, out int height))
            {
                int maxDimension = Mathf.Max(width, height);
                importer.maxTextureSize = Mathf.NextPowerOfTwo(maxDimension);
            }

            // 当前平台压缩格式 ASTC 6x6
            BuildTarget buildTarget = EditorUserBuildSettings.activeBuildTarget;
            string platform = GetPlatformString(buildTarget);

            var platformSettings = new TextureImporterPlatformSettings
            {
                name = platform,
                overridden = true,
                format = TextureImporterFormat.ASTC_6x6,
                maxTextureSize = importer.maxTextureSize
            };

            importer.SetPlatformTextureSettings(platformSettings);
        }

        /// <summary>
        /// 读取 PNG/JPEG 文件头获取图片尺寸，不加载完整图片
        /// </summary>
        private static bool TryReadImageSize(string path, out int width, out int height)
        {
            width = 0;
            height = 0;

            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
                byte[] header = new byte[2];
                fs.Read(header, 0, 2);

                // JPEG: FF D8
                if (header[0] == 0xFF && header[1] == 0xD8)
                {
                    while (fs.Position < fs.Length - 1)
                    {
                        fs.Read(header, 0, 2);
                        if (header[0] != 0xFF)
                            continue;

                        byte marker = header[1];
                        // SOF markers
                        if (marker == 0xC0 || marker == 0xC1 || marker == 0xC2)
                        {
                            byte[] sof = new byte[7];
                            fs.Read(sof, 0, 7);
                            height = (sof[1] << 8) | sof[2];
                            width = (sof[3] << 8) | sof[4];
                            return true;
                        }

                        // Skip variable-length segments
                        if (marker >= 0xC0 && marker <= 0xFE && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
                            continue;

                        byte[] len = new byte[2];
                        fs.Read(len, 0, 2);
                        int skip = ((len[0] << 8) | len[1]) - 2;
                        if (skip > 0)
                            fs.Seek(skip, SeekOrigin.Current);
                    }
                    return false;
                }

                // PNG: check 8-byte signature
                byte[] signature = new byte[6];
                fs.Read(signature, 0, 6);
                if (header[0] == 0x89 && header[1] == 0x50 &&
                    signature[0] == 0x4E && signature[1] == 0x47 &&
                    signature[2] == 0x0D && signature[3] == 0x0A &&
                    signature[4] == 0x1A && signature[5] == 0x0A)
                {
                    fs.Seek(8, SeekOrigin.Current); // skip IHDR length + tag
                    byte[] dims = new byte[8];
                    fs.Read(dims, 0, 8);
                    width  = (dims[0] << 24) | (dims[1] << 16) | (dims[2] << 8) | dims[3];
                    height = (dims[4] << 24) | (dims[5] << 16) | (dims[6] << 8) | dims[7];
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private static string GetPlatformString(BuildTarget target)
        {
            switch (target)
            {
                case BuildTarget.iOS:
                    return "iPhone";
                case BuildTarget.Android:
                    return "Android";
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                case BuildTarget.StandaloneOSX:
                case BuildTarget.StandaloneLinux64:
                    return "Standalone";
                default:
                    return "Standalone";
            }
        }
    }
}
