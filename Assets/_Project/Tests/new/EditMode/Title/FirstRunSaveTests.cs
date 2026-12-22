using System;
using System.IO;
using BunDauPeo.Boot;
using BunDauPeo.Core;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Hộp lần đầu ở Tiêu đề (spec 5.7): "lần đầu" = chưa có save hoặc save có dấu Reset.
    public class FirstRunSaveTests
    {
        private string _dir;
        private string _path;
        private SaveService _service;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(_dir);
            _path = Path.Combine(_dir, "save.json");
            _service = new SaveService(_path);
        }

        [TearDown]
        public void TearDown()
        {
            // ResetToDefaults đưa GameLanguage.Current về En.
            GameLanguage.Current = Language.Vi;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void DeleteAll_LocalProgressGone()
        {
            var progress = new LocalProgress(() => File.Exists(_path));
            Assert.IsFalse(progress.Exists, "chưa lưu");
            Assert.IsTrue(_service.Save(new PlayerSave()));
            Assert.IsTrue(progress.Exists);

            Assert.IsTrue(_service.DeleteAll());
            Assert.IsFalse(progress.Exists);
            Assert.IsFalse(progress.FirstRunPending, "không có hàm đọc dấu thì coi là false");
        }

        [Test]
        public void ResetToDefaults_SetsShowFirstRunBox_OnDisk()
        {
            var a = TestData.Character("a");
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a);
            var session = new GameSession(_service, TestData.Catalog(a), config);
            var progress = new LocalProgress(() => File.Exists(_path), () => new SaveService(_path).Load()?.ShowFirstRunBox == true);
            Assert.IsTrue(progress.Exists, "game mới ghi save ngay");
            Assert.IsFalse(progress.FirstRunPending, "game mới không có dấu");

            Assert.IsTrue(session.ResetToDefaults());
            Assert.IsTrue(new SaveService(_path).Load().ShowFirstRunBox);
            Assert.IsTrue(progress.FirstRunPending);

            Assert.IsTrue(session.ClearFirstRunBox());
            Assert.IsFalse(new SaveService(_path).Load().ShowFirstRunBox);
            Assert.IsFalse(progress.FirstRunPending);

            // Đang tắt thì không ghi file.
            File.Delete(_path);
            Assert.IsTrue(session.ClearFirstRunBox());
            Assert.IsFalse(File.Exists(_path));
        }

        // Tiêu đề đọc dấu mỗi lần chạm: không có file thì không đọc gì; file đang bị khoá là "không có dấu", không phải save hỏng.
        [Test]
        public void ReadFirstRunPending_NoFile_Flag_LockedFile()
        {
            Assert.IsFalse(OnlineStartup.ReadFirstRunPending(_path), "chưa có save");
            Assert.IsFalse(File.Exists(_path + ".corrupt"), "không có file thì không giữ bản hỏng");

            Assert.IsTrue(_service.Save(new PlayerSave { ShowFirstRunBox = true }));
            Assert.IsTrue(OnlineStartup.ReadFirstRunPending(_path));

            var before = File.ReadAllBytes(_path);
            using (new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.IsFalse(OnlineStartup.ReadFirstRunPending(_path), "file đang bị khoá");
            CollectionAssert.AreEqual(before, File.ReadAllBytes(_path), "không ghi đè save");
            Assert.IsFalse(File.Exists(_path + ".corrupt"), "khoá không phải hỏng");
        }

        [Test]
        public void OldSaveWithoutField_ReadsFalse()
        {
            File.WriteAllText(_path, "{\"Version\":1}");
            var loaded = _service.Load();
            Assert.IsNotNull(loaded);
            Assert.IsFalse(loaded.ShowFirstRunBox);
        }
    }
}
