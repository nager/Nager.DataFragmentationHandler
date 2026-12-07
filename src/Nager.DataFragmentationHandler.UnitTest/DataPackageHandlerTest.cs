using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Nager.DataFragmentationHandler.UnitTest.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Nager.DataFragmentationHandler.UnitTest
{
    [TestClass]
    public class DataPackageHandlerTest
    {
        private int _receivedDataPackageCount = 0;
        private DataPackage _dataPackage;

        private readonly SemaphoreSlim _semaphoreSlim = new SemaphoreSlim(0);

        [TestMethod]
        public void DataPackageHandler_BufferSizeTooSmall()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzerMock = new Mock<IDataPackageAnalyzer>();

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzerMock.Object, bufferSize: 5, loggerMock.Object);
            Assert.ThrowsExactly<BufferSizeTooSmallException>(() =>
            {
                dataPackageHandler.AddData([0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09]);
            });
        }

        [TestMethod]
        public void DataPackageHandler_BufferCleanupViaMove()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0x01, 0xff);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, bufferSize: 9, loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x01, 0x11, 0xff, 0x01, 0x11]);
            dataPackageHandler.AddData([0xff, 0x01, 0x02, 0x03, 0x04]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(1000);

            Assert.IsFalse(isTimeout, "Run into timeout");
            Assert.AreEqual(2, this._receivedDataPackageCount);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0x01, 0x11, 0xff }, this._dataPackage.RawData));
        }

        [TestMethod]
        public void DataPackageHandler_BufferCleanupViaRemove()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0xf1, 0xff);

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, bufferSize: 5, loggerMock.Object);
            dataPackageHandler.NewDataPackage += this.NewDataPackage;
            dataPackageHandler.AddData([0x01, 0x02, 0x03, 0x04, 0x05]);
            dataPackageHandler.AddData([0xf1, 0x11, 0xff]);
            dataPackageHandler.NewDataPackage -= this.NewDataPackage;

            var isTimeout = !this._semaphoreSlim.Wait(1000);

            Assert.IsFalse(isTimeout, "Run into timeout");
            Assert.AreEqual(1, this._receivedDataPackageCount);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0xf1, 0x11, 0xff }, this._dataPackage.RawData));
        }

        [TestMethod]
        public void DataPackageHandler_BufferCleanupViaRemove_KeepsNewestData()
        {
            var loggerMock = LoggerHelper.GetLogger<DataPackageHandler>();
            var dataPackageAnalyzer = new StartEndTokenDataPackageAnalyzer(0xf1, 0xff);
            var receivedDataPackages = new List<DataPackage>();

            var dataPackageHandler = new DataPackageHandler(dataPackageAnalyzer, bufferSize: 6, loggerMock.Object);
            dataPackageHandler.NewDataPackage += receivedDataPackages.Add;

            var task = Task.Run(() =>
            {
                dataPackageHandler.AddData([0xf1, 0xaa, 0xbb, 0xcc]);
                dataPackageHandler.AddData([0xf1, 0xdd, 0xff]);
            });

            Assert.IsTrue(task.Wait(1000), "Run into timeout");
            Assert.HasCount(1, receivedDataPackages);
            Assert.IsTrue(Enumerable.SequenceEqual(new byte[] { 0xf1, 0xdd, 0xff }, receivedDataPackages[0].RawData));
        }

        private void NewDataPackage(DataPackage dataPackage)
        {
            this._receivedDataPackageCount++;
            this._dataPackage = dataPackage;

            this._semaphoreSlim.Release();
        }
    }
}
