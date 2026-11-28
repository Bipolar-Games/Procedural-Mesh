# Procedural-Mesh

Kształt mesha generuje asset (`ScriptableObject`), a `ProceduralMeshController` dostarcza go do komponentów `MeshFilter` i `MeshCollider`.

## Kiedy używać

- Mesh wynika z parametrów, które chcesz zmieniać w inspektorze albo z kodu, z podglądem także w edit mode.
- Wiele obiektów ma mieć ten sam kształt i zmieniać się razem (jeden asset, jeden współdzielony mesh).
- W grze trzeba zamrozić obecny kształt jednego obiektu, a pozostałe mają dalej podążać za assetem.

## Kiedy NIE używać

- **Kształt się nie zmienia.** Zrób asset `Mesh` (np. przez **Export Mesh**) i przypisz go zwyczajnie.
- **Każdy obiekt ma inny kształt zmieniany na bieżąco.** Jeden asset to jeden kształt; potrzebny byłby osobny asset na obiekt.
- **`SkinnedMeshRenderer`** nie jest obsługiwany.
- **Ciężka deformacja wielu obiektów co klatkę.** Moduł buduje mesh w głównym wątku, bez Job System.

## Szybki start

Nowy kształt to klasa dziedzicząca po `ProceduralMesh` z jedną wymaganą metodą `BuildMesh`:

```csharp
using Bipolar.ProceduralMeshes;
using UnityEngine;

[CreateAssetMenu(menuName = "Procedural Meshes/Quad")]
public class QuadMesh : ProceduralMesh
{
    [SerializeField]
    [Min(0)]
    private float size = 1;
    public float Size
    {
        get => size;
        set => SetValue(ref size, value);
    }

    public override void Validate()
    {
        size = Mathf.Max(size, 0);
    }

    public override void BuildMesh(Mesh mesh)
    {
        mesh.vertices = new[] { Vector3.zero, new Vector3(0, size), new Vector3(size, size), new Vector3(size, 0) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals();
    }
}
```

Konfiguracja w Unity:

1. Utwórz asset z menu **Create** (ścieżka z `CreateAssetMenu`).
2. Dodaj do obiektu komponent **Bipolar > Procedural Mesh Controller**.
3. Przypisz asset do pola **Source**.
4. Sprawdź listy **Mesh Filters** i **Mesh Colliders**. Po dodaniu komponentu wypełniają się komponentami z obiektu **i jego dzieci**, więc usuń te, które mają zostać nietknięte. Materiał i `MeshRenderer` dodajesz sam.

Zasady dla autora kształtu:

- `BuildMesh` dostaje pusty mesh. Ma go wypełnić, nie tworzyć nowego.
- Przekazany mesh i jego geometria zależą tylko od assetu, nie od obiektu na scenie.
- Setter nie jest wymagany. Jeśli go dodajesz, użyj `SetValue(ref pole, value)`: sprawdza, czy wartość się zmieniła, wywołuje `Validate()` i oznacza mesh do przebudowy.
- `SetValue` wymaga zwykłego pola; właściwości `[field: SerializeField]` nie da się przekazać przez `ref`.
- Jeśli zmieniasz dane inaczej niż przez `SetValue` (np. element tablicy), wywołaj `MarkDirty()`. Bez tego kształt się nie zmieni.
- `[Min]` i `[Range]` działają tylko w inspektorze. Ograniczenia dla zmian z kodu wpisz w `Validate()`.
- Nadpisując `OnValidate` lub `OnDisable`, użyj `override` i wywołaj metodę bazową. `base.OnDisable()` niszczy współdzielony mesh.

## Działanie kontrolera

### `enabled` i detach

`enabled` decyduje, **czy** cele dostają mesh. `IsDetached` decyduje, **który**.

| Stan kontrolera | W celach z listy |
|---|---|
| włączony, attached | współdzielony mesh assetu |
| włączony, detached | własna, zamrożona kopia |
| wyłączony | żaden mesh od kontrolera |

- Detach działa tylko w działającej grze. W inspektorze poza grą to pole nazywa się **Start Detached** i oznacza odłączenie po starcie.
- Zamrożony kształt przetrwa wyłączenie i włączenie komponentu oraz obiektu. `IsDetached = false` niszczy kopię.
- Detach bez `Source` wyświetla ostrzeżenie i zostawia kontroler jako attached.
- Klon odłączonego kontrolera też startuje jako detached, ale kopiuje **aktualny** kształt assetu.

### Kiedy cele się aktualizują

- Filtry w `LateUpdate`, collidery w `FixedUpdate` (w edit mode jedne i drugie w `LateUpdate`).
- `Refresh()` aktualizuje wszystko natychmiast. Użyj go, gdy zaraz po zmianie parametru robisz raycast, oraz przy `Time.timeScale = 0`, bo wtedy `FixedUpdate` nie działa.
- Zmiana `Source` i `IsDetached`, włączenie i wyłączenie kontrolera oraz `Add`/`Remove` na celach działają od razu.

### Cele

- Włączony kontroler **przywraca swój mesh** celom z listy. Żeby przypisać celowi coś innego, najpierw usuń go z listy albo wyłącz kontroler.
- Usunięty cel traci mesh kontrolera. Mesh przypisany przez kogoś innego zostaje.
- Jeden cel obsługuje tylko jeden kontroler. Drugi pomija go, zgłasza błąd i przejmuje cel po zwolnieniu.
- `MeshFilter` i `MeshCollider` to osobne zbiory. Uproszczony collider zrobisz drugim kontrolerem z innym assetem, który na liście ma tylko collider.

### `OnMeshChanged`

Znaczy: **odczytaj `CurrentMesh` od nowa**. Przychodzi po zmianie kształtu assetu lub `Source` (attached) oraz po detach i attach. Nie przychodzi po zmianie assetu w stanie detached, po samym włączeniu lub wyłączeniu ani po zmianie list celów.

```csharp
private void OnEnable()
{
    controller.OnMeshChanged += RefreshView;
    RefreshView(controller);
}

private void OnDisable()
{
    controller.OnMeshChanged -= RefreshView;
}

private void RefreshView(ProceduralMeshController changedController)
{
    var mesh = changedController.CurrentMesh;
    if (mesh == null)
        return;

    // read the mesh
}
```

- Przy subskrypcji sam odczytaj aktualny stan.
- Event leci po aktualizacji filtrów. Collidery w grze mogą się zmienić dopiero w następnym `FixedUpdate`.
- Event przychodzi też w edit mode.

## Najważniejsze API

| Typ / metoda | Do czego |
|---|---|
| `ProceduralMesh` | bazowy asset kształtu |
| `BuildMesh(Mesh)` | wypełnia mesh geometrią |
| `Validate()` | poprawia wartości parametrów |
| `SetValue(ref field, value)` | ciało settera (`protected`) |
| `MarkDirty()` | wymusza przebudowę (`protected`) |
| `SharedMesh` | współdzielony mesh, budowany tylko w razie potrzeby |
| `Version` | rośnie przy każdej zmianie kształtu |
| `ProceduralMeshController` | dostarcza mesh do celów |
| `Source` | asset kształtu |
| `MeshFilters`, `MeshColliders` | cele jako `ICollection<T>` |
| `IsDetached` | zamrożenie kształtu |
| `CurrentMesh` | współdzielony albo własny mesh; może być `null` |
| `Refresh()` | natychmiastowa aktualizacja; nic nie robi przy wyłączonym kontrolerze |
| `OnMeshChanged` | powiadomienie o zmianie `CurrentMesh` |

W edytorze asset ma podgląd mesha, a w menu kontekstowym **Export Mesh**, które obok niego zapisuje kopię jako zwykły asset `Mesh`. Najpierw w oknie Project można zmienić proponowaną nazwę: **Enter** tworzy asset, **Esc** anuluje eksport.

## Czego nie robić

- **Nie modyfikuj ani nie niszcz `SharedMesh` i `CurrentMesh`.** Zmiana współdzielonego mesha dotknie wszystkich, którzy go używają. Jeśli potrzebujesz własnej wersji, zrób kopię przez `Instantiate` i sam ją zniszcz.
- Nie przechowuj na stałe referencji do `CurrentMesh`. Po detach, attach lub zmianie `Source` to inny obiekt.
- Nie zmieniaj listy celów w trakcie `foreach` po niej.
- Nie licz na zapis zamrożonego kształtu. Istnieje tylko w pamięci w trakcie gry.
- Pilnuj, żeby `BuildMesh` nie zgłaszał wyjątków. Po błędzie następny odczyt może zwrócić pusty lub niepełny mesh bez ponownej próby.

## Przykłady

W folderze `Examples/`: dysk, stożek, kropla i drzwi z otworem.

`OneSidedDoorCollider` liczy `BoxCollider`y z wymiarów w `Source`, a nie z mesha. Po detach i zmianie assetu collidery mogą więc nie pasować do zamrożonego kształtu.

## Zależności

Brak zależności od innych modułów i paczek.

Założenia projektowe i lista tasków: [ProceduralMesh_zalozenia_i_taski.md](ProceduralMesh_zalozenia_i_taski.md).
