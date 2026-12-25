using System;
using System.IO;
using EfsTools.Qualcomm;
using EfsTools.Resourses;

namespace EfsTools.Utils
{
    /// <summary>Reads uploaded files back over the same connection and compares them with the computer files.</summary>
    internal sealed class UploadVerifier
    {
        private const int NvItemDataSize = 128;

        private readonly Logger _logger;
        private readonly QcdmManager _manager;

        private int _differentCount;
        private int _fileCount;

        public UploadVerifier(QcdmManager manager, Logger logger)
        {
            _manager = manager;
            _logger = logger;
        }

        /// <returns>The number of files that differ. NV items are reported but not counted.</returns>
        public int Verify(string computerPath, string efsPath, bool processNvItems)
        {
            _logger.LogInfo(Strings.QcdmVerifying);
            VerifyDirectory(computerPath, efsPath);
            if (processNvItems)
            {
                VerifyNvItems(computerPath);
            }

            _logger.LogInfo(Strings.QcdmVerifyResultFormat, _fileCount, _differentCount);
            return _differentCount;
        }

        private void VerifyDirectory(string computerPath, string efsPath)
        {
            foreach (var directory in Directory.EnumerateDirectories(computerPath))
            {
                VerifyDirectory(directory, $"{efsPath}{Path.GetFileName(directory)}/");
            }

            foreach (var file in Directory.EnumerateFiles(computerPath))
            {
                if (!PathUtils.IsNvItemFileName(file))
                {
                    VerifyFile(file, PathUtils.RemoveExtraData(Path.GetFileName(file), efsPath));
                }
            }
        }

        private void VerifyFile(string computerPath, string efsPath)
        {
            try
            {
                var expected = File.ReadAllBytes(computerPath);
                var actual = ReadFile(efsPath);
                ++_fileCount;
                if (!expected.AsSpan().SequenceEqual(actual))
                {
                    ++_differentCount;
                    _logger.LogWarning(Strings.QcdmVerifyDifferentFormat, efsPath, expected.Length, actual.Length,
                        expected.AsSpan().CommonPrefixLength(actual));
                }
            }
            catch (Exception e)
            {
                _logger.LogError(Strings.QcdmErrorOnVerifyFormat, efsPath, e.Message);
            }
        }

        private byte[] ReadFile(string efsPath)
        {
            using (var input = FileUtils.PhoneOpenRead(_manager, efsPath))
            using (var output = new MemoryStream())
            {
                StreamUtils.Copy(input, output);
                input.Close();
                return output.ToArray();
            }
        }

        private void VerifyNvItems(string computerPath)
        {
            for (ushort nvItemId = 1; nvItemId < ushort.MaxValue; ++nvItemId)
            {
                var path = Path.Combine(computerPath, PathUtils.GetNvItemFileName(nvItemId));
                if (File.Exists(path))
                {
                    VerifyNvItem(path, nvItemId);
                }
            }
        }

        private void VerifyNvItem(string path, ushort nvItemId)
        {
            try
            {
                // The device always answers with a full item, and known items are cut to their real size.
                var expected = File.ReadAllBytes(path).AsSpan();
                var actual = _manager.Nv.ReadRequired(nvItemId);
                expected = expected[..Math.Min(expected.Length, NvItemDataSize)];
                if (expected.CommonPrefixLength(actual) < Math.Min(expected.Length, actual.Length))
                {
                    _logger.LogWarning(Strings.QcdmVerifyNvDifferentFormat, nvItemId);
                }
            }
            catch (QcdmCommandRejectedException)
            {
                _logger.LogWarning(Strings.QcdmVerifyNvUnreadableFormat, nvItemId);
            }
            catch (Exception e)
            {
                _logger.LogError(Strings.QcdmErrorOnVerifyFormat, Path.GetFileName(path), e.Message);
            }
        }
    }
}
