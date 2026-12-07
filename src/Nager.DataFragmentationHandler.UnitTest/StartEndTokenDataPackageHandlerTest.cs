using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nager.DataFragmentationHandler.UnitTest.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Nager.DataFragmentationHandler.UnitTest
{
    [TestClass]
    public class StartEndTokenDataPackageHandlerTest
    {
        private int _receivedDataPackageCount = 0;
        private DataPackage _dataPackage;

        private readonly SemaphoreSlim _semaphoreSlim = new SemaphoreSlim(0);

        [TestMethod]
        public void DataPackageHandler_CompleteDataPackage()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0x01, 0x02);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x01, 0x10, 0x68, 0x65, 0x6c, 0x6c, 0x6f, 0x02]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(1000);

            Assert.IsFalse(isTimeout, "Run into timeout");
            Assert.AreEqual(1, this._receivedDataPackageCount);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x10, 0x68, 0x65, 0x6c, 0x6c, 0x6f, 0x02 }, this._dataPackage.RawData));
        }

        [TestMethod]
        public void DataPackageHandler_FragmentedData()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0x01, 0x02);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x01]);
            dataPackageHandler.AddData([0x10, 0x68, 0x65]);
            dataPackageHandler.AddData([0x6c, 0x6c, 0x6f, 0x02]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(1000);

            Assert.IsFalse(isTimeout, "Run into timeout");
            Assert.AreEqual(1, this._receivedDataPackageCount);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x10, 0x68, 0x65, 0x6c, 0x6c, 0x6f, 0x02 }, this._dataPackage.RawData));
        }

        [TestMethod]
        public void DataPackageHandler_MultipleDataPackagePartsWithCorruptDataPackageOnStart()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0x01, 0x02);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x50, 0x02, 0x01]);
            dataPackageHandler.AddData([0x10, 0x68, 0x65]);
            dataPackageHandler.AddData([0x6c, 0x6c, 0x6f, 0x02]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(1000);

            Assert.IsFalse(isTimeout, "Run into timeout");
            Assert.AreEqual(1, this._receivedDataPackageCount);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x10, 0x68, 0x65, 0x6c, 0x6c, 0x6f, 0x02 }, this._dataPackage.RawData));
        }

        [TestMethod]
        public void DataPackageHandler_MultipleDataPackagePartsWithCorruptDataPackageOnStart1()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0x01, 0x02);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00]);
            dataPackageHandler.AddData([0x00, 0x00, 0x00]);
            dataPackageHandler.AddData([0x01, 0x00, 0x02]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(1000);

            Assert.IsFalse(isTimeout, "Run into timeout");
            Assert.AreEqual(1, this._receivedDataPackageCount);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x00, 0x02 }, this._dataPackage.RawData));
        }

        [TestMethod]
        public void DataPackageHandler_StartTokenFollowedByStartToken()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0x01, 0x02);
            var receivedDataPackages = new List<DataPackage>();
            var truncatedDataRemovedCount = 0;

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += receivedDataPackages.Add;
            dataPackageHandler.TruncatedDataRemoved += () => truncatedDataRemovedCount++;

            var task = Task.Run(() => dataPackageHandler.AddData([0x01, 0x01, 0x10, 0x02]));

            Assert.IsTrue(task.Wait(1000), "Run into timeout");
            Assert.AreEqual(1, truncatedDataRemovedCount);
            Assert.HasCount(1, receivedDataPackages);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x10, 0x02 }, receivedDataPackages[0].RawData));
        }

        [TestMethod]
        public void DataPackageHandler_TruncatedDataPackage_TruncatedDataRemovedOnce()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0x01, 0x02);
            var receivedDataPackages = new List<DataPackage>();
            var truncatedDataRemovedCount = 0;

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, logger: loggerMock.Object);
            dataPackageHandler.NewDataPackage += receivedDataPackages.Add;
            dataPackageHandler.TruncatedDataRemoved += () => truncatedDataRemovedCount++;
            dataPackageHandler.AddData([0x01, 0xaa, 0x01, 0xbb, 0x02]);

            Assert.AreEqual(1, truncatedDataRemovedCount);
            Assert.HasCount(1, receivedDataPackages);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0xbb, 0x02 }, receivedDataPackages[0].RawData));
        }

        private void NewDataPackage(DataPackage dataPackage)
        {
            this._receivedDataPackageCount++;
            this._dataPackage = dataPackage;

            this._semaphoreSlim.Release();
        }
    }
}
