using App.Infra.Display;
using Moq;
using Xunit;

namespace Tests.Infra.Display;

public class DisplayerMoqTests
{
    [Fact]
    public void Displayer_MoqVerification_ShouldTrackCallsCorrectly()
    {

        var mockDisplayer = new Mock<IDisplayer>();
        var mockDisplayable = new Mock<IDisplayable>();
        mockDisplayable.Setup(d => d.Render()).Returns("Rendered from mock");

        mockDisplayer.Object.Display("Hello from Moq");
        mockDisplayer.Object.Display(mockDisplayable.Object);

        mockDisplayer.Verify(d => d.Display("Hello from Moq"), Times.Once);
        mockDisplayer.Verify(d => d.Display(mockDisplayable.Object), Times.Once);
    }

    [Theory]
    [InlineData("Помилка: не знайдено")]
    [InlineData("Інформаційне повідомлення")]
    public void Displayer_MoqParameterized_ShouldHandleDifferentInputs(string message)
    {

        var mock = new Mock<IDisplayer>();

        mock.Object.Display(message);

        mock.Verify(d => d.Display(It.Is<string>(s => s.Contains(message))), Times.Once);
    }
}
