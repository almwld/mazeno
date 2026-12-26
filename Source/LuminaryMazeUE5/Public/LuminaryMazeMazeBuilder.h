#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "LuminaryMazeMazeBuilder.generated.h"

class UInstancedStaticMeshComponent;
class UStaticMesh;

UCLASS()
class LUMINARYMAZEUE5_API ALuminaryMazeMazeBuilder : public AActor
{
    GENERATED_BODY()

public:
    ALuminaryMazeMazeBuilder();

protected:
    virtual void BeginPlay() override;

    UPROPERTY(EditAnywhere, Category = "Maze", meta = (ClampMin = "5", ClampMax = "51"))
    int32 MazeSize = 21;

    UPROPERTY(EditAnywhere, Category = "Maze", meta = (ClampMin = "100.0"))
    float CellSize = 420.0f;

    UPROPERTY(EditAnywhere, Category = "Maze", meta = (ClampMin = "100.0"))
    float WallHeight = 460.0f;

private:
    void GenerateMaze();
    void BuildGeometry();
    int32 CellIndex(int32 X, int32 Y) const;

    TArray<uint8> Cells;
    UPROPERTY()
    TObjectPtr<UInstancedStaticMeshComponent> GroundInstances;

    UPROPERTY()
    TObjectPtr<UInstancedStaticMeshComponent> WallInstances;

    UPROPERTY()
    TObjectPtr<UStaticMesh> CubeMesh;
};
