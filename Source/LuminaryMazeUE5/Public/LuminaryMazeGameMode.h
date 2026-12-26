#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "LuminaryMazeGameMode.generated.h"

UCLASS()
class LUMINARYMAZEUE5_API ALuminaryMazeGameMode : public AGameModeBase
{
    GENERATED_BODY()

public:
    ALuminaryMazeGameMode();

protected:
    virtual void BeginPlay() override;

    UPROPERTY(EditDefaultsOnly, Category = "Luminary Maze")
    TSubclassOf<class ALuminaryMazeMazeBuilder> MazeBuilderClass;
};
