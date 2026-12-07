using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nager.DataFragmentationHandler.UnitTest.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Nager.DataFragmentationHandler.UnitTest
{
    [TestClass]
    public class StartTokenWithLengthInfoDataPackageHandlerTest
    {
        private int _receivedDataPackageCount = 0;
        private DataPackage _dataPackage;

        private readonly SemaphoreSlim _semaphoreSlim = new SemaphoreSlim(0);

        [TestMethod]
        public void MessageHandler_CompleteMessageWithPartOfNext()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartTokenWithLengthInfoDataPackageAnalyzer(0x01);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x01, 0x06, 0x10, 0x65, 0x6c, 0x6c, 0x01, 0x06]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(1000);

            Assert.IsFalse(isTimeout, "Run into timeout");
            Assert.AreEqual(1, this._receivedDataPackageCount);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x06, 0x10, 0x65, 0x6c, 0x6c }, this._dataPackage.RawData));
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x10, 0x65, 0x6c, 0x6c }, this._dataPackage.Data.ToArray()));
        }

        [TestMethod]
        public void MessageHandler_FragmentedData()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartTokenWithLengthInfoDataPackageAnalyzer(0x01);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x01]);
            dataPackageHandler.AddData([0x06, 0x10, 0x65, 0x6c, 0x6c]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(1000);

            Assert.IsFalse(isTimeout, "Run into timeout");
            Assert.AreEqual(1, this._receivedDataPackageCount);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x06, 0x10, 0x65, 0x6c, 0x6c }, this._dataPackage.RawData));
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x10, 0x65, 0x6c, 0x6c }, this._dataPackage.Data.ToArray()));
        }

        [TestMethod]
        public void MessageHandler_InvalidLengthInfoData()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartTokenWithLengthInfoDataPackageAnalyzer(0x01);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x01, 0x00, 0x00, 0x00, 0x00, 0x00]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(100);

            Assert.IsTrue(isTimeout, "Run not into timeout, no data available");
            Assert.AreEqual(0, this._receivedDataPackageCount);
        }

        [TestMethod]
        public void MessageHandler_GarbageBeforeStartToken()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartTokenWithLengthInfoDataPackageAnalyzer(0x01);
            var receivedDataPackages = new List<DataPackage>();
            var truncatedDataRemovedCount = 0;

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += receivedDataPackages.Add;
            dataPackageHandler.TruncatedDataRemoved += () => truncatedDataRemovedCount++;
            dataPackageHandler.AddData([0xaa, 0xbb, 0x01, 0x04, 0x10, 0x11]);

            Assert.AreEqual(1, truncatedDataRemovedCount);
            Assert.HasCount(1, receivedDataPackages);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x04, 0x10, 0x11 }, receivedDataPackages[0].RawData));
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x10, 0x11 }, receivedDataPackages[0].Data.ToArray()));
        }

        [TestMethod]
        public void MessageHandler_StartTokenIsLastByte()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartTokenWithLengthInfoDataPackageAnalyzer(0x01);
            var receivedDataPackages = new List<DataPackage>();

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += receivedDataPackages.Add;
            dataPackageHandler.AddData([0xaa, 0x01]);
            dataPackageHandler.AddData([0x04, 0x10, 0x11]);

            Assert.HasCount(1, receivedDataPackages);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x04, 0x10, 0x11 }, receivedDataPackages[0].RawData));
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x10, 0x11 }, receivedDataPackages[0].Data.ToArray()));
        }

        [TestMethod]
        public void MessageHandler_GarbageBeforeStartToken_FragmentedData()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartTokenWithLengthInfoDataPackageAnalyzer(0x01);
            var receivedDataPackages = new List<DataPackage>();

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += receivedDataPackages.Add;
            dataPackageHandler.AddData([0xaa, 0xbb, 0x01, 0x05, 0x10]);
            dataPackageHandler.AddData([0x11, 0x12]);

            Assert.HasCount(1, receivedDataPackages);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x05, 0x10, 0x11, 0x12 }, receivedDataPackages[0].RawData));
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x10, 0x11, 0x12 }, receivedDataPackages[0].Data.ToArray()));
        }

        [TestMethod]
        public void MessageHandler_LengthInfoTooSmall()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartTokenWithLengthInfoDataPackageAnalyzer(0x01);
            var receivedDataPackages = new List<DataPackage>();

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += receivedDataPackages.Add;
            dataPackageHandler.AddData([0x01, 0x01, 0x01, 0x03, 0x10]);

            Assert.HasCount(1, receivedDataPackages);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x03, 0x10 }, receivedDataPackages[0].RawData));
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x10 }, receivedDataPackages[0].Data.ToArray()));
        }

        private void NewDataPackage(DataPackage dataPackage)
        {
            this._receivedDataPackageCount++;
            this._dataPackage = dataPackage;

            this._semaphoreSlim.Release();
        }
    }
}
