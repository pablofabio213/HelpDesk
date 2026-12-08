
using HelpDesk.Core;
using Xunit;

namespace HelpDesk.Tests.Unit
{
    public class SlaCalculatorTests
    {
        private readonly SlaCalculator calculator = new SlaCalculator();

        [Fact]
        public void CalculateSlaDeadline_Critical_ReturnsFourHours()
        {
            var createdAt = DateTimeOffset.UtcNow;

            var result = calculator.CalculateSlaDeadline(createdAt, Priority.Critical);

            Assert.Equal(createdAt.AddHours(4), result);
        }

        [Fact]
        public void CalculateSlaDeadline_High_ReturnsEightHours()
        {
            var createdAt = DateTimeOffset.UtcNow;

            var result = calculator.CalculateSlaDeadline(createdAt, Priority.High);

            Assert.Equal(createdAt.AddHours(8), result);
        }

        [Fact]
        public void CalculateSlaDeadline_Normal_ReturnsTwentyFourHours()
        {
            var createdAt = DateTimeOffset.UtcNow;

            var result = calculator.CalculateSlaDeadline(createdAt, Priority.Normal);

            Assert.Equal(createdAt.AddHours(24), result);
        }

        [Fact]
        public void CalculateSlaDeadline_Low_ReturnsSeventyTwoHours()
        {
            var createdAt = DateTimeOffset.UtcNow;

            var result = calculator.CalculateSlaDeadline(createdAt, Priority.Low);

            Assert.Equal(createdAt.AddHours(72), result);
        }


        [Fact]
        public void CalculateSlaDeadline_InvalidPriority_ThrowsException()
        {
            var createdAt = DateTimeOffset.UtcNow;

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                calculator.CalculateSlaDeadline(createdAt, (Priority)999));
        }

    }
}
