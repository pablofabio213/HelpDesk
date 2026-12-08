
using HelpDesk.Core;
using Xunit;

namespace HelpDesk.Tests.Unit
{
    public class StatusTransitionValidatorTests
    {
        private readonly StatusTransitionValidator validator =
            new StatusTransitionValidator();

        [Theory]
        [InlineData(Status.New, Status.InProgress)]
        [InlineData(Status.New, Status.Cancelled)]
        [InlineData(Status.InProgress, Status.Resolved)]
        [InlineData(Status.InProgress, Status.Cancelled)]
        [InlineData(Status.Resolved, Status.Closed)]
        public void IsTransitionAllowed_ValidTransition_ReturnsTrue(
            Status from, Status to)
        {
            var result = validator.IsTransitionAllowed(from, to);

            Assert.True(result);
        }

        [Theory]
        [InlineData(Status.New, Status.Closed)]
        [InlineData(Status.Closed, Status.New)]
        [InlineData(Status.Cancelled, Status.InProgress)]
        [InlineData(Status.Resolved, Status.New)]
        [InlineData(Status.InProgress, Status.Closed)]
        public void IsTransitionAllowed_InvalidTransition_ReturnsFalse(
            Status from, Status to)
        {
            var result = validator.IsTransitionAllowed(from, to);

            Assert.False(result);
        }
    }
}
