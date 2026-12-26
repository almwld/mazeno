#include "LuminaryMazeGameMode.h"
#include "LuminaryMazeMazeBuilder.h"
#include "Engine/World.h"
#include "GameFramework/DefaultPawn.h"

ALuminaryMazeGameMode::ALuminaryMazeGameMode()
{
    DefaultPawnClass = ADefaultPawn::StaticClass();
}

void ALuminaryMazeGameMode::BeginPlay()
{
    Super::BeginPlay();

    if (UWorld* World = GetWorld())
    {
        FActorSpawnParameters SpawnParameters;
        SpawnParameters.SpawnCollisionHandlingOverride =
            ESpawnActorCollisionHandlingMethod::AlwaysSpawn;

        World->SpawnActor<ALuminaryMazeMazeBuilder>(
            MazeBuilderClass ? MazeBuilderClass : ALuminaryMazeMazeBuilder::StaticClass(),
            FVector::ZeroVector,
            FRotator::ZeroRotator,
            SpawnParameters);
    }
}
