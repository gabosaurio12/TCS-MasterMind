using MasterMind_Server.Exceptions;
using MasterMind_Server.Services.ClassHelpers;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class AvatarImageProcessorTests
    {
        private static readonly string ImageTooLargeMessage = ErrorMessages.ImageTooLarge.ToString();

        private const int SmallSide = 100;
        private const int MaximumSide = 512;
        private const int MaximumDecodedDimension = 8000;
        private const int ExtremeWidth = 5000;
        private const int ExtremeHeight = 10;
        private const int MaximumBytes = 102400;
        private const int MaximumBlackBrightness = 30;

        [Test]
        public void TestCompressPngReturnsJpegFormat()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreatePng(SmallSide, SmallSide));

            Assert.That(IsJpeg(result), Is.True);
        }

        [Test]
        public void TestCompressNoiseImageStaysWithinMaximumBytes()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreatePng(MaximumSide, MaximumSide));

            Assert.That(result.Length, Is.LessThanOrEqualTo(MaximumBytes));
        }

        [Test]
        public void TestCompressMaximumSideImageKeepsSize()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreatePng(MaximumSide, MaximumSide));

            Assert.That(SizeOf(result), Is.EqualTo(new Size(MaximumSide, MaximumSide)));
        }

        [Test]
        public void TestCompressOneAboveMaximumSideScalesDown()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreatePng(MaximumSide + 1, MaximumSide + 1));

            Assert.That(SizeOf(result).Width, Is.EqualTo(MaximumSide));
        }

        [Test]
        public void TestCompressOnePixelImageKeepsSize()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreatePng(1, 1));

            Assert.That(SizeOf(result), Is.EqualTo(new Size(1, 1)));
        }

        [Test]
        public void TestCompressLandscapeImageKeepsAspectRatio()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreatePng(MaximumSide * 2, MaximumSide));

            Assert.That(SizeOf(result), Is.EqualTo(new Size(MaximumSide, MaximumSide / 2)));
        }

        [Test]
        public void TestCompressPortraitImageKeepsAspectRatio()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreatePng(MaximumSide, MaximumSide * 2));

            Assert.That(SizeOf(result), Is.EqualTo(new Size(MaximumSide / 2, MaximumSide)));
        }

        [Test]
        public void TestCompressExtremeWideImageKeepsHeightAtLeastOne()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreatePng(ExtremeWidth, ExtremeHeight));

            Assert.That(SizeOf(result).Height, Is.EqualTo(1));
        }

        [Test]
        public void TestCompressMaximumDecodedWidthIsAccepted()
        {
            var source = AvatarImageFactory.CreatePng(MaximumDecodedDimension, 1);

            Assert.DoesNotThrow(() => AvatarImageProcessor.Compress(source));
        }

        [Test]
        public void TestCompressMaximumDecodedHeightIsAccepted()
        {
            var source = AvatarImageFactory.CreatePng(1, MaximumDecodedDimension);

            Assert.DoesNotThrow(() => AvatarImageProcessor.Compress(source));
        }

        [Test]
        public void TestCompressWidthAboveMaximumDecodedThrowsImageTooLarge()
        {
            var source = AvatarImageFactory.CreatePng(MaximumDecodedDimension + 1, 1);

            Assert.That(
                () => AvatarImageProcessor.Compress(source),
                Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo(ImageTooLargeMessage));
        }

        [Test]
        public void TestCompressHeightAboveMaximumDecodedThrowsImageTooLarge()
        {
            var source = AvatarImageFactory.CreatePng(1, MaximumDecodedDimension + 1);

            Assert.That(
                () => AvatarImageProcessor.Compress(source),
                Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo(ImageTooLargeMessage));
        }

        [Test]
        public void TestCompressEmptyArrayThrowsInvalidImage()
        {
            Assert.That(
                () => AvatarImageProcessor.Compress(new byte[0]),
                Throws.TypeOf<ArgumentException>().With.Message.EqualTo(ErrorMessages.InvalidImage.ToString()));
        }

        [Test]
        public void TestCompressGarbageBytesThrowsInvalidImage()
        {
            Assert.That(
                () => AvatarImageProcessor.Compress(AvatarImageFactory.CreateInvalidImage()),
                Throws.TypeOf<ArgumentException>().With.Message.EqualTo(ErrorMessages.InvalidImage.ToString()));
        }

        [Test]
        public void TestCompressNullThrowsInvalidImage()
        {
            Assert.That(
                () => AvatarImageProcessor.Compress(null),
                Throws.TypeOf<ArgumentException>().With.Message.EqualTo(ErrorMessages.InvalidImage.ToString()));
        }

        [Test]
        public void TestCompressSignatureOnlyThrowsInvalidImage()
        {
            Assert.That(
                () => AvatarImageProcessor.Compress(AvatarImageFactory.CreatePngSignatureOnly()),
                Throws.TypeOf<ArgumentException>().With.Message.EqualTo(ErrorMessages.InvalidImage.ToString()));
        }

        [Test]
        public void TestCompressInvalidImageKeepsInnerException()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => AvatarImageProcessor.Compress(AvatarImageFactory.CreateInvalidImage()));

            Assert.That(exception.InnerException, Is.Not.Null);
        }

        [Test]
        public void TestCompressTransparentImageIsFlattenedOnBlack()
        {
            var result = AvatarImageProcessor.Compress(AvatarImageFactory.CreateTransparentPng(SmallSide, SmallSide));

            Assert.That(BrightnessOfFirstPixel(result), Is.LessThan(MaximumBlackBrightness));
        }

        [Test]
        public void TestCompressSameContentTwiceReturnsValidJpegBothTimes()
        {
            var source = AvatarImageFactory.CreatePng(SmallSide, SmallSide);
            AvatarImageProcessor.Compress(source);

            Assert.That(IsJpeg(AvatarImageProcessor.Compress(source)), Is.True);
        }

        [Test]
        public void TestCompressDoesNotModifySourceBytes()
        {
            var source = AvatarImageFactory.CreatePng(SmallSide, SmallSide);
            var copy = (byte[])source.Clone();
            AvatarImageProcessor.Compress(source);

            Assert.That(source, Is.EqualTo(copy));
        }

        private static Size SizeOf(byte[] content)
        {
            using (var stream = new MemoryStream(content))
            using (var image = Image.FromStream(stream))
            {
                return image.Size;
            }
        }

        private static bool IsJpeg(byte[] content)
        {
            using (var stream = new MemoryStream(content))
            using (var image = Image.FromStream(stream))
            {
                return image.RawFormat.Equals(ImageFormat.Jpeg);
            }
        }

        private static int BrightnessOfFirstPixel(byte[] content)
        {
            using (var stream = new MemoryStream(content))
            using (var bitmap = new Bitmap(stream))
            {
                Color pixel = bitmap.GetPixel(0, 0);
                return pixel.R + pixel.G + pixel.B;
            }
        }
    }
}
