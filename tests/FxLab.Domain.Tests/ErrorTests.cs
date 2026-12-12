namespace FxLab.Domain.Tests;

public class ErrorTests
{
    [Fact]
    public void Create_WithoutField_FieldIsNull()
    {
        var error = new Error("rfq.invalid", "Invalid RFQ.");

        Assert.Null(error.Field);
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        Assert.Equal(
            new Error("rfq.invalid", "Invalid.", "strike"),
            new Error("rfq.invalid", "Invalid.", "strike"));
    }
}