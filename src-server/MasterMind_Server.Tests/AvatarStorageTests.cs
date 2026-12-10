using MasterMind_Server.Services.ClassHelpers;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.IO;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class AvatarStorageTests
    {
        private const string FileName = "storagetest_avatar.jpg";
        private const string Username = "clean_user";
        private const string FileNamePattern = @"^avatar_7_clean_user_\d{8}_\d{9}\.jpg$";
        private const int PlayerId = 7;

        private static readonly byte[] Content = { 1, 2, 3, 4, 5 };
        private static readonly byte[] OtherContent = { 9, 8, 7 };

        [SetUp]
        public void SetUp()
        {
            AvatarTestFiles.DeleteAll();
        }

        [TearDown]
        public void TearDown()
        {
            AvatarTestFiles.DeleteAll();
        }

        [Test]
        public void TestGetAvatarDirectoryCreatesMissingFolder()
        {
            DeleteDirectory();
            AvatarStorage.GetAvatarDirectory();

            Assert.That(Directory.Exists(AvatarTestFiles.GetDirectory()), Is.True);
        }

        [Test]
        public void TestGetAvatarDirectoryCalledTwiceReturnsSamePath()
        {
            string first = AvatarStorage.GetAvatarDirectory();

            Assert.That(AvatarStorage.GetAvatarDirectory(), Is.EqualTo(first));
        }

        [Test]
        public void TestGetAvatarDirectoryEndsWithAvatarsFolder()
        {
            Assert.That(AvatarStorage.GetAvatarDirectory(), Does.EndWith("Avatars"));
        }

        [Test]
        public void TestBuildFileNameFollowsPattern()
        {
            Assert.That(AvatarStorage.BuildFileName(PlayerId, Username), Does.Match(FileNamePattern));
        }

        [Test]
        public void TestBuildFileNameZeroIdKeepsZero()
        {
            Assert.That(AvatarStorage.BuildFileName(0, Username), Does.StartWith("avatar_0_"));
        }

        [Test]
        public void TestBuildFileNameMaximumIdKeepsValue()
        {
            Assert.That(AvatarStorage.BuildFileName(int.MaxValue, Username), Does.StartWith("avatar_2147483647_"));
        }

        [Test]
        public void TestBuildFileNameNullUsernameUsesUnknown()
        {
            Assert.That(AvatarStorage.BuildFileName(PlayerId, null), Does.StartWith("avatar_7_unknown_"));
        }

        [Test]
        public void TestBuildFileNameEmptyUsernameUsesUnknown()
        {
            Assert.That(AvatarStorage.BuildFileName(PlayerId, string.Empty), Does.StartWith("avatar_7_unknown_"));
        }

        [Test]
        public void TestBuildFileNameInvalidCharactersAreReplaced()
        {
            Assert.That(AvatarStorage.BuildFileName(PlayerId, "a/b\\c:d*e?"), Does.StartWith("avatar_7_a_b_c_d_e__"));
        }

        [Test]
        public void TestBuildFileNameCleanUsernameIsKept()
        {
            Assert.That(AvatarStorage.BuildFileName(PlayerId, Username), Does.StartWith("avatar_7_clean_user_"));
        }

        [Test]
        public void TestSaveThenReadReturnsSameContent()
        {
            AvatarStorage.Save(Content, FileName);

            Assert.That(AvatarStorage.Read(FileName), Is.EqualTo(Content));
        }

        [Test]
        public void TestSaveCreatesFile()
        {
            AvatarStorage.Save(Content, FileName);

            Assert.That(AvatarTestFiles.Exists(FileName), Is.True);
        }

        [Test]
        public void TestSaveSameNameOverwritesContent()
        {
            AvatarStorage.Save(Content, FileName);
            AvatarStorage.Save(OtherContent, FileName);

            Assert.That(AvatarStorage.Read(FileName), Is.EqualTo(OtherContent));
        }

        [Test]
        public void TestSaveEmptyContentCreatesEmptyFile()
        {
            AvatarStorage.Save(new byte[0], FileName);

            Assert.That(AvatarTestFiles.GetLength(FileName), Is.EqualTo(0));
        }

        [Test]
        public void TestSaveInvalidFileNameThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => AvatarStorage.Save(Content, "bad|name.jpg"));
        }

        [Test]
        public void TestSaveNullContentThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => AvatarStorage.Save(null, FileName));
        }

        [Test]
        public void TestReadMissingFileReturnsEmptyArray()
        {
            Assert.That(AvatarStorage.Read(FileName), Is.Empty);
        }

        [Test]
        public void TestReadMissingFileDoesNotReturnNull()
        {
            Assert.That(AvatarStorage.Read(FileName), Is.Not.Null);
        }

        [Test]
        public void TestReadEmptyFileNameReturnsEmptyArray()
        {
            Assert.That(AvatarStorage.Read(string.Empty), Is.Empty);
        }

        [Test]
        public void TestReadNullFileNameThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => AvatarStorage.Read(null));
        }

        [Test]
        public void TestDeleteExistingFileRemovesIt()
        {
            AvatarStorage.Save(Content, FileName);
            AvatarStorage.Delete(FileName);

            Assert.That(AvatarTestFiles.Exists(FileName), Is.False);
        }

        [Test]
        public void TestDeleteNullFileNameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => AvatarStorage.Delete(null));
        }

        [Test]
        public void TestDeleteEmptyFileNameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => AvatarStorage.Delete(string.Empty));
        }

        [Test]
        public void TestDeleteMissingFileDoesNotThrow()
        {
            Assert.DoesNotThrow(() => AvatarStorage.Delete(FileName));
        }

        [Test]
        public void TestDeleteSameFileTwiceDoesNotThrow()
        {
            AvatarStorage.Save(Content, FileName);
            AvatarStorage.Delete(FileName);

            Assert.DoesNotThrow(() => AvatarStorage.Delete(FileName));
        }

        [Test]
        public void TestDeleteLockedFileDoesNotThrow()
        {
            AvatarStorage.Save(Content, FileName);
            using (new FileStream(AvatarTestFiles.GetPath(FileName), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.DoesNotThrow(() => AvatarStorage.Delete(FileName));
            }
        }

        [Test]
        public void TestDeleteLockedFileKeepsFile()
        {
            AvatarStorage.Save(Content, FileName);
            using (new FileStream(AvatarTestFiles.GetPath(FileName), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                AvatarStorage.Delete(FileName);
            }

            Assert.That(AvatarTestFiles.Exists(FileName), Is.True);
        }

        private static void DeleteDirectory()
        {
            string directory = AvatarTestFiles.GetDirectory();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
