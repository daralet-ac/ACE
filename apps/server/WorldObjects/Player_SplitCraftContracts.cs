using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;

namespace ACE.Server.WorldObjects;

partial class Player
{
    /// <summary>
    /// The crafting-skill contracts for skills added by the Tailoring and Blacksmithing splits (Weaving, Armorsmithing) are
    /// given like the others when HornOfHometownComplete is stamped. Characters who stamped it before these contracts
    /// existed are given them here, once (SplitCraftContractsGiven), so an abandoned contract isn't given back.
    /// </summary>
    public void GiveSplitCraftContracts()
    {
        if (GetProperty(PropertyBool.SplitCraftContractsGiven) == true)
        {
            return;
        }

        var contracts = SplitCraftContracts.Ids.Select(id => ContractManager.GetContractFromDat(id)).ToList();

        // an older portal.dat without these contracts: try again on a later login, once the dat has them
        if (contracts.Any(c => c == null))
        {
            return;
        }

        SetProperty(PropertyBool.SplitCraftContractsGiven, true);

        foreach (var contract in contracts)
        {
            if (
                SplitCraftContracts.ShouldGive(
                    QuestManager.HasQuest(contract.QuestflagStarted),
                    ContractManager.HasContract(contract.ContractId)
                )
            )
            {
                ContractManager.Add((int)contract.ContractId);
            }
        }
    }
}

public static class SplitCraftContracts
{
    public static readonly IReadOnlyList<uint> Ids = new[]
    {
        (uint)ContractId.Contract_376_Crafting_Skill__Armorsmithing,
        (uint)ContractId.Contract_377_Crafting_Skill__Weaving,
    };

    /// <summary>
    /// A character is given a split craft's contract only if they already have its start flag and don't have the contract.
    /// </summary>
    public static bool ShouldGive(bool hasStartFlag, bool hasContract) => hasStartFlag && !hasContract;
}
