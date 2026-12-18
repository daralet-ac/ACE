using ACE.Database.Models.World;
using ACE.Entity.Enum;
using ACE.Server.Managers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class RecipeMergeTests
{
    [TestMethod]
    public void MergesResult_PlainRecipe()
    {
        Assert.IsTrue(RecipeManager.MergesResult(new Recipe()));
    }

    [TestMethod]
    public void MergesResult_ModsOnTargetOrSource_StillMerges()
    {
        var mod = new RecipeMod();
        mod.RecipeModsInt.Add(new RecipeModsInt { Index = (sbyte)ModificationType.SuccessTarget });
        mod.RecipeModsBool.Add(new RecipeModsBool { Index = (sbyte)ModificationType.SuccessSource });

        var recipe = new Recipe();
        recipe.RecipeMod.Add(mod);

        Assert.IsTrue(RecipeManager.MergesResult(recipe));
    }

    [TestMethod]
    public void MergesResult_ModOnResult_DoesNotMerge()
    {
        foreach (var index in new[] { ModificationType.SuccessResult, ModificationType.FailureResult })
        {
            var mod = new RecipeMod();
            mod.RecipeModsDID.Add(new RecipeModsDID { Index = (sbyte)index });

            var recipe = new Recipe();
            recipe.RecipeMod.Add(mod);

            Assert.IsFalse(RecipeManager.MergesResult(recipe), index.ToString());
        }
    }
}
