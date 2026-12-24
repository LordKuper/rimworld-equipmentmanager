using System.Collections.Generic;
using JetBrains.Annotations;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Equipment;

[UsedImplicitly]
internal sealed class JobDriverAcquireGear : JobDriver
{
    private static NativeEquipmentManagement? Management =>
        Current.Game?.GetComponent<EquipmentManagerGameComponent>().NativeGear;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => Management?.CanRunPickup(pawn, job) != true);
        var id = job.loadID;
        AddFinishAction(_ => Management?.FinishPickup(pawn, id));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
            .FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_General.Do(() =>
        {
            if (Management?.TryCompletePickup(pawn, job) != true)
            {
                EndJobWith(JobCondition.Incompletable);
            }
        });
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return Management?.CanRunPickup(pawn, job) == true && pawn.HasReserved(job.targetA, job);
    }
}