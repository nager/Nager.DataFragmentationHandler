using System;

namespace Nager.DataFragmentationHandler
{
    /// <summary>
    /// StartToken with message length info on second position DataPackageAnalyzer
    /// </summary>
    public class StartTokenWithLengthInfoDataPackageAnalyzer : IDataPackageAnalyzer
    {
        private readonly byte _startToken;

        /// <summary>
        /// StartToken with message length info on second position DataPackageAnalyzer
        /// </summary>
        /// <param name="startToken"></param>
        public StartTokenWithLengthInfoDataPackageAnalyzer(
            byte startToken)
        {
            this._startToken = startToken;
        }

        /// <inheritdoc/>
        public DataPackageAnalyzeResult Analyze(Span<byte> data)
        {
            var messageStartIndex = data.IndexOf(this._startToken);
            if (messageStartIndex == -1)
            {
                // Truncated message without startToken available
                return new DataPackageAnalyzeResult
                {
                    Status = DataPackageStatus.Truncated,
                    EndIndex = data.Length
                };
            }

            if (messageStartIndex > 0)
            {
                // Data before the startToken can never become a valid message
                return new DataPackageAnalyzeResult
                {
                    Status = DataPackageStatus.Truncated,
                    EndIndex = messageStartIndex
                };
            }

            if (data.Length < 2)
            {
                // Only startToken is available, wait for more data
                return new DataPackageAnalyzeResult
                {
                    Status = DataPackageStatus.Uncompleted
                };
            }

            var messageLength = data[1];
            if (messageLength < 2)
            {
                // Corrupt message length, a message contains at least the startToken and the length info
                return new DataPackageAnalyzeResult
                {
                    Status = DataPackageStatus.Truncated,
                    EndIndex = 1
                };
            }

            if (messageLength > data.Length)
            {
                // Wait for more data
                return new DataPackageAnalyzeResult
                {
                    Status = DataPackageStatus.Uncompleted
                };
            }

            return new DataPackageAnalyzeResult
            {
                Status = DataPackageStatus.Available,
                StartIndex = 0,
                EndIndex = messageLength,
                ContentStartIndex = 2, //StartToken + LengthInfo
                ContentEndIndex = messageLength
            };
        }
    }
}
