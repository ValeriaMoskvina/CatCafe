using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.UnitTests;

public class CatCoefficientsTests
{
    [Fact]
    public void Default_HasAllCoefficientsSetToOne()
    {
        var coeff = CatCoefficients.Default;

        Assert.Equal(1.0, coeff.Tactility);
        Assert.Equal(1.0, coeff.Happiness);
        Assert.Equal(1.0, coeff.Satiety);
    }

    [Fact]
    public void Constructor_StoresValuesAccurately()
    {
        var coeff = new CatCoefficients(1.5, 0.8, 1.2);

        Assert.Equal(1.5, coeff.Tactility);
        Assert.Equal(0.8, coeff.Happiness);
        Assert.Equal(1.2, coeff.Satiety);
    }
}
