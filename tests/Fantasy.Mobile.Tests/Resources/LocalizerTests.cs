using System.Collections;
using System.Globalization;
using Fantasy.Mobile.Core.Resources;

namespace Fantasy.Mobile.Tests.Resources;

[TestClass]
public class LocalizerTests
{
    [TestMethod]
    public void BothLanguages_HaveTheSameKeys() =>
        CollectionAssert.AreEquivalent(Keys(CultureInfo.InvariantCulture), Keys(new CultureInfo("es")));

    [TestMethod]
    public void UnknownKey_ReturnsTheKey() => Assert.AreEqual("NoExiste", Localizer.Get("NoExiste"));

    private static List<string> Keys(CultureInfo culture) => Localizer.Resources
        .GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
        .Cast<DictionaryEntry>()
        .Select(x => (string)x.Key)
        .ToList();
}
