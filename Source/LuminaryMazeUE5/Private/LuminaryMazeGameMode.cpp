#include "LuminaryMazeGameMode.h"
#include "LuminaryMazeMazeBuilder.h"
#include "Engine/World.h"
#include "GameFramework/DefaultPawn.h"
#include "GameFramework/PlayerStart.h"

ALuminaryMazeGameMode::ALuminaryMazeGameMode()
{
    DefaultPawnClass = ADefaultPawn::StaticClass();
}

void ALuminaryMazeGameMode::BeginPlay()
{
    Super::BeginPlay();

    if (UWorld* World = GetWorld())
    {
        World->SpawnActor<APlayerStart>(APlayerStart::StaticClass(),
            FVector(420.0f, 420.0f, 140.0f), FRotator::ZeroRotator);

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
