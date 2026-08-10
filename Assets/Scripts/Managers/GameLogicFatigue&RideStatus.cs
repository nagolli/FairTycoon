using System;
using PlasticGui.WorkspaceWindow.Items;

public partial class GameLogic
{
    private void inAssemblyRide(AttractionItem item, bool toMounted)
    {
        double maintenanceCost = item.data.cost.daily;
        money -= maintenanceCost;
        item.UpdateBenefit(-maintenanceCost);
        stats.costs += maintenanceCost;
        RideFunctionState state = checkMalfunctionOrAccident(item);
        switch (state)
        {
            case RideFunctionState.ok:
                item.assemblyDays -= 1;
                if (toMounted && item.firstBuild)
                    fatigueBuildDecrease(item);
                if (item.assemblyDays == 0)
                {
                    item.firstBuild = false;
                    item.nextDayState = toMounted ? RideStates.Off : RideStates.Disassembling;
                }
                break;
            case RideFunctionState.malfunction:
                break;
            case RideFunctionState.broken:
                item.nextDayState = RideStates.Broken;
                if (toMounted)
                    fatigueBuildIncrease(item);
                break;
            case RideFunctionState.destroyed:
                eraseRide(item);
                if (toMounted)
                {
                    fatigueBuildIncrease(item);
                    fatigueBuildIncrease(item);
                }
                break;
        }
    }


    private RideFunctionState checkMalfunctionOrAccident(AttractionItem item)
    {
        bool isMalfunction = UnityEngine.Random.value > item.trailers.reliability;
        bool isBroken = UnityEngine.Random.value < item.trailers.risk;
        bool isDestroyed = isBroken && UnityEngine.Random.value < item.trailers.risk;
        return isDestroyed ? RideFunctionState.destroyed : isBroken ? RideFunctionState.broken : isMalfunction ? RideFunctionState.malfunction : RideFunctionState.ok;
    }


    // Una atraccion desmontada no genera ninguno efecto, es gratis tenerla en standby
    private void dissassembledRide(AttractionItem item) { }

    // Una atraccion cerrada genera agotamiento pasivamente
    private void closedRide(AttractionItem item)
    {
        fatigueBuildIncrease(item);
    }

    private void onOpenedRide(AttractionItem item)
    {
        double maintenanceCost = item.data.cost.daily;
        money -= maintenanceCost;
        item.UpdateBenefit(-maintenanceCost);
        stats.costs += maintenanceCost;
    }

    //Al montar una atraccion en un pueblo la primera vez, reduce la fatiga
    private void fatigueBuildDecrease(AttractionItem item)
    {
        double baseFatigue = 0.0005 * item.getAppeal(DemographicKeys.mean);
        currentPlace.accumFatigue = Math.Max(0, currentPlace.accumFatigue - baseFatigue);
    }

    //Cada día que la atraccion esta montada pero cerrada
    private void fatigueBuildIncrease(AttractionItem item)
    {   // 1 infantil, 2 moderada, 3 thrilling, 4 coaster, 2 espectáculo, 1 puesto, 1 servicio
        int sizeFactor = item.getCategory() switch
        {
            CategoriesKeys.kids => 1,
            CategoriesKeys.services => 0,
            CategoriesKeys.stall => 1,
            CategoriesKeys.moderate => 2,
            CategoriesKeys.thrilling => 2,
            CategoriesKeys.rollerCoaster => 2,
            _ => 0
        };
        double baseFatigue = 0.00002 * sizeFactor;
        currentPlace.accumFatigue = Math.Min(1, currentPlace.accumFatigue + baseFatigue);
    }

    //Cada vez que alguien se monta en una atracción, aplica fatiga
    private double fatigueIncrease(AttractionItem item, DemographicKeys demographic, Town town, int q)
    {
        double appeal = item.getAppeal(demographic);
        if (q <= 0) return 0;
        double baseFatigue = appeal == 0 ? 0 : (1 / appeal);

        double modifier = 1.0;

        if (demographic == DemographicKeys.children && item.hasEffect(RideEffects.fatigueReductionChildren))
        {
            modifier *= item.getEffectValue(RideEffects.fatigueReductionChildren);
        }
        if (demographic == DemographicKeys.teens && item.hasEffect(RideEffects.fatigueReductionTeens))
        {
            modifier *= item.getEffectValue(RideEffects.fatigueReductionTeens);
        }
        if (demographic == DemographicKeys.adults && item.hasEffect(RideEffects.fatigueReductionAdults))
        {
            modifier *= item.getEffectValue(RideEffects.fatigueReductionAdults);
        }
        if (demographic == DemographicKeys.elders && item.hasEffect(RideEffects.fatigueReductionElders))
        {
            modifier *= item.getEffectValue(RideEffects.fatigueReductionElders);
        }
        if (item.hasEffect(RideEffects.fatigueDoubleChance) && UnityEngine.Random.value < item.getEffectValue(RideEffects.fatigueDoubleChance))
        {
            modifier *= 2;
        }
        if (item.hasEffect(RideEffects.fatigueInverseChance) && UnityEngine.Random.value < item.getEffectValue(RideEffects.fatigueInverseChance))
        {
            modifier *= -1;
        }
        if (item.currentPrice == 0 || (item.hasEffect(RideEffects.fatigueNoConsumeChance) && UnityEngine.Random.value < item.getEffectValue(RideEffects.fatigueNoConsumeChance)))
        {
            modifier *= 0;
        }

        double priceModifier =
        item.currentPrice == 0 ? 0 : (
        0.1 * (item.data.expectedPrice - item.currentPrice) *
        (demographic == DemographicKeys.children ? 0 : (demographic == DemographicKeys.teens ? 0.1 : 0.2)) * (1 - (item.hasEffect(RideEffects.priceTolerance) ? item.getEffectValue(RideEffects.priceTolerance) : 0))
        );
        double usageRatio = (double)q / Math.Max(1, stats.visitors);
        double fatigue = 0.000001 * baseFatigue * (modifier + priceModifier) * usageRatio;

        currentPlace.accumFatigue = Math.Min(1, currentPlace.accumFatigue + fatigue);
        return fatigue;
    }
}
