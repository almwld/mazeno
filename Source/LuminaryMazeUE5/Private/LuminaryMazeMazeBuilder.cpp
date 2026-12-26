#include "LuminaryMazeMazeBuilder.h"

#include "Components/InstancedStaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "UObject/ConstructorHelpers.h"

ALuminaryMazeMazeBuilder::ALuminaryMazeMazeBuilder()
{
    PrimaryActorTick.bCanEverTick = false;
    SetActorTickEnabled(false);

    GroundInstances = CreateDefaultSubobject<UInstancedStaticMeshComponent>(TEXT("GroundInstances"));
    SetRootComponent(GroundInstances);

    WallInstances = CreateDefaultSubobject<UInstancedStaticMeshComponent>(TEXT("WallInstances"));
    WallInstances->SetupAttachment(RootComponent);

    static ConstructorHelpers::FObjectFinder<UStaticMesh> CubeFinder(
        TEXT("/Engine/BasicShapes/Cube.Cube"));
    if (CubeFinder.Succeeded())
    {
        CubeMesh = CubeFinder.Object;
        GroundInstances->SetStaticMesh(CubeMesh);
        WallInstances->SetStaticMesh(CubeMesh);
    }

    GroundInstances->SetCollisionEnabled(ECollisionEnabled::QueryAndPhysics);
    WallInstances->SetCollisionEnabled(ECollisionEnabled::QueryAndPhysics);
}

void ALuminaryMazeMazeBuilder::BeginPlay()
{
    Super::BeginPlay();

    GenerateMaze();
    BuildGeometry();
}

int32 ALuminaryMazeMazeBuilder::CellIndex(const int32 X, const int32 Y) const
{
    return Y * MazeSize + X;
}

void ALuminaryMazeMazeBuilder::GenerateMaze()
{
    MazeSize = FMath::Clamp(MazeSize, 5, 51);
    if ((MazeSize % 2) == 0)
    {
        --MazeSize;
    }

    Cells.Init(1, MazeSize * MazeSize);

    TArray<FIntPoint> Stack;
    Stack.Add(FIntPoint(1, 1));
    Cells[CellIndex(1, 1)] = 0;

    FRandomStream Random(FDateTime::UtcNow().GetTicks());

    while (!Stack.IsEmpty())
    {
        const FIntPoint Current = Stack.Last();
        TArray<FIntPoint> Directions = {
            FIntPoint(0, -2), FIntPoint(2, 0),
            FIntPoint(0, 2), FIntPoint(-2, 0)
        };

        for (int32 Index = Directions.Num() - 1; Index > 0; --Index)
        {
            Directions.Swap(Index, Random.RandRange(0, Index));
        }

        bool bAdvanced = false;
        for (const FIntPoint& Direction : Directions)
        {
            const FIntPoint Next = Current + Direction;
            if (Next.X <= 0 || Next.Y <= 0 ||
                Next.X >= MazeSize - 1 || Next.Y >= MazeSize - 1)
            {
                continue;
            }

            if (Cells[CellIndex(Next.X, Next.Y)] == 0)
            {
                continue;
            }

            const FIntPoint Between = Current + FIntPoint(Direction.X / 2, Direction.Y / 2);
            Cells[CellIndex(Between.X, Between.Y)] = 0;
            Cells[CellIndex(Next.X, Next.Y)] = 0;
            Stack.Add(Next);
            bAdvanced = true;
            break;
        }

        if (!bAdvanced)
        {
            Stack.Pop();
        }
    }
}

void ALuminaryMazeMazeBuilder::BuildGeometry()
{
    if (!CubeMesh || !GroundInstances || !WallInstances || Cells.IsEmpty())
    {
        UE_LOG(LogTemp, Error, TEXT("Luminary Maze: cube mesh or maze data is unavailable."));
        return;
    }

    const float Half = CellSize * 0.5f;
    const float WorldExtent = MazeSize * CellSize;

    const FTransform GroundTransform(
        FRotator::ZeroRotator,
        FVector(WorldExtent * 0.5f - Half, WorldExtent * 0.5f - Half, -50.0f),
        FVector(WorldExtent / 100.0f, WorldExtent / 100.0f, 1.0f));
    GroundInstances->AddInstance(GroundTransform);

    for (int32 Y = 0; Y < MazeSize; ++Y)
    {
        for (int32 X = 0; X < MazeSize; ++X)
        {
            if (Cells[CellIndex(X, Y)] == 0)
            {
                continue;
            }

            const FVector Location(
                X * CellSize,
                Y * CellSize,
                WallHeight * 0.5f);

            const FTransform WallTransform(
                FRotator::ZeroRotator,
                Location,
                FVector(CellSize * 0.96f / 100.0f,
                        CellSize * 0.96f / 100.0f,
                        WallHeight / 100.0f));
            WallInstances->AddInstance(WallTransform);
        }
    }

    UE_LOG(LogTemp, Display, TEXT("Luminary Maze: generated %dx%d maze with %d wall instances."),
        MazeSize, MazeSize, WallInstances->GetInstanceCount());
}
