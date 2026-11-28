# Moduł Procedural Mesh (Unity): założenia projektu i lista tasków

Aktualizacja: 2026-11-28. Testy zaznaczone w sekcji o Unity wykonano przed przejściem na `ICollection<T>` i dodaniem rejestru. Te zmiany skompilowano tylko poza edytorem.

Oznaczenia: **(propozycja)** to szczegół, który nie został jeszcze osobno potwierdzony. **(otwarte)** wymaga decyzji.

## 1. Cel

Moduł do tworzenia proceduralnych meshy w Unity. Kształt generuje asset (ScriptableObject), a komponent na scenie podpina wynik do komponentów Unity. Wiele obiektów może współdzielić jeden asset, a w runtime można "zamrozić" konkretny kształt. Moduł ma być łatwy w użyciu dla człowieka i dla agenta (Claude).

## 2. Założenia architektury

### 2.1 Asset `ProceduralMesh` (ScriptableObject)

- Autor assetu dziedziczy po `ProceduralMesh` i musi zaimplementować tylko metodę budującą. Metoda przebudowuje przekazany mesh, nie zwraca nowego.
- Ta metoda to `BuildMesh(Mesh)`.
- `Validate()` można opcjonalnie nadpisać, żeby pilnować poprawnych wartości. Ograniczenia z atrybutów `Min` i `Range` nie chronią zmian z kodu, więc trzeba je powtórzyć w `Validate()`.
- Parametry kształtu to pola w assecie. Z jednego typu można tworzyć wiele assetów o różnych parametrach.
- Asset trzyma **współdzielony mesh** (`SharedMesh`):
  - tworzony leniwie przy pierwszym odczycie,
  - przebudowywany w miejscu (`Clear()` + budowanie), tylko gdy wersja się zmieniła,
  - `HideFlags.HideAndDontSave`, niszczony w `OnDisable` assetu,
  - pola mesha i zbudowanej wersji mają `[System.NonSerialized]`, żeby po przeładowaniu skryptów mesh powstał od nowa.
- Asset ma licznik `Version`, zwiększany przez `MarkDirty()`. Wiele zmian przed następnym odczytem daje jedno budowanie.
- Setter parametru nie jest wymagany. Jeśli autor go dodaje, używa `SetValue`, które pomija niezmienioną wartość, a po zmianie wywołuje `Validate()` i `MarkDirty()`:
  ```csharp
  public float Radius
  {
      get => radius;
      set => SetValue(ref radius, value);
  }
  ```
  Wymaga to zwykłego pola; właściwości `[field: SerializeField]` nie można przekazać przez `ref`.
- **Brak eventu zmiany assetu.** Kontrolery sprawdzają `Version`.
- W edit mode `MarkDirty()` wywołuje `EditorApplication.QueuePlayerLoopUpdate()` (tylko w edytorze), żeby kontrolery dostały aktualizację także wtedy, gdy scena się nie zmieniła.
- `OnValidate` assetu wywołuje tylko `Validate()` i `MarkDirty()`. Asset nie ma eventu zmiany.

### 2.2 Komponent `ProceduralMeshController`

- Jeden kontroler, **bez `RequireComponent`**, może leżeć na dowolnym obiekcie.
- Trzyma referencję do assetu (`source`) oraz listy celów: `MeshFilter` i `MeshCollider`. Później opcjonalnie `SkinnedMeshRenderer`.
- Cele są wystawione jako `ICollection<T>`: to zbiory, kolejność nie ma znaczenia, a kontroler nie dostaje metod `Add`/`Remove`. Obsługują je kontenery `MeshFilterTargets` i `MeshColliderTargets` (baza `MeshTargets<T>`), które trzymają serializowaną listę `targets`.
- `Add` od razu przypisuje bieżący mesh, a `Remove` i `Clear` od razu go zdejmują. `Add` pomija `null` i duplikaty. Inspektor i Undo zmieniają listę z pominięciem tych metod, więc kontener nadal wykrywa zmiany przy synchronizacji.
- Jeden stan i jeden własny mesh dla wszystkich celów, więc wygląd i fizyka nie rozjeżdżają się w obrębie kontrolera.
- `Reset()` wypełnia listy przez `GetComponentsInChildren`.
- `CurrentMesh` zwraca własny mesh w stanie detached, a w stanie attached `source.SharedMesh` (lub `null` bez `source`). Działa także przy wyłączonym kontrolerze. Dla innych skryptów jest tylko do odczytu: nie wolno go zmieniać ani niszczyć.

### 2.3 `enabled` oraz Attach / Detach

Dwie niezależne zasady:

- **`enabled` decyduje, czy kontroler dostarcza celom mesh.**
- **Attach / detach decyduje, który to mesh.**

| Stan kontrolera | W celach z listy |
|---|---|
| włączony, attached | współdzielony mesh assetu |
| włączony, detached | własny mesh kontrolera |
| wyłączony, w obu stanach | żaden mesh od kontrolera |

- Wyłączenie nie niszczy własnego mesha, więc zamrożony kształt przetrwa wyłączenie i włączenie (np. pooling).
- Cel usunięty z listy też traci mesh kontrolera.
- Przy zdejmowaniu kontroler ustawia `null` tylko tam, gdzie nadal siedzi mesh, który sam przypisał.
- Żeby wykryć usunięcie z listy, kontener pamięta cele, którym przypisał mesh (bez serializacji, bo `OnDisable` zdejmuje wszystko).
- Włączony kontroler przywraca swój mesh celowi z listy, któremu coś podmieniło mesh.

Attach / Detach:

- **Detached:** kontroler ma kopię aktualnego kształtu (`Instantiate(source.SharedMesh)`) i ignoruje zmiany assetu. Kopia dziedziczy `hideFlags`, więc trzeba je ustawić jawnie i na pewno ją zniszczyć.
- Attach niszczy własny mesh i wraca do współdzielonego.
- **Działają tylko w runtime**, żeby w edytorze nie powstawały meshe zapisywane w scenie. W edit mode kontroler zawsze jest attached.
- Stanem steruje właściwość `IsDetached` z setterem (celowo właściwość, nie publiczne metody) i jedno serializowane pole `isDetached`. W działającej grze to bieżący stan, a poza nią ustawienie startowe. Przypisanie `IsDetached = IsDetached;` w `OnValidate` obsługuje checkbox w inspektorze, dlatego setter porównuje wartość z faktycznym stanem (czy istnieje własny mesh):
  ```csharp
  set
  {
      isDetached = value;
      if (Application.IsPlaying(this) == false)
          return;

      if (isDetached && detachedMesh == null)
          Detach();
      else if (detachedMesh && isDetached == false)
          Attach();
  }
  ```
- `CurrentMesh` i wersja geometrii zależą od tego, czy istnieje własny mesh, a nie od pola. Dzięki temu w edit mode cele dostają współdzielony mesh także przy zaznaczonej opcji.
- `Application.IsPlaying(this)` zamiast `Application.isPlaying`: asset prefaba edytowany w trakcie Play Mode nie należy do działającej gry.
- `Awake` wykonuje `IsDetached = isDetached;`.
- Inspektor pokazuje to pole jako **Start Detached** (poza grą) albo **Is Detached** (w grze), z odpowiednim tooltipem. Nie ma ostrzeżenia w edit mode.
- Klon odłączonego kontrolera też startuje jako detached, ale kopiuje aktualny kształt assetu, nie zamrożony mesh oryginału.
- Detach bez `source` tylko ostrzega i zostawia kontroler jako attached.
- Stały kształt zapisany w projekcie: komenda kontekstowa **Export Mesh** na assecie zapisuje kopię `SharedMesh` jako zwykły asset `Mesh`.
- Podgląd assetu w edytorze pokazuje `SharedMesh`; edytor go nie zmienia i nie niszczy.

### 2.4 Odświeżanie

Kontroler ma `[ExecuteAlways]` i sprawdza `Version` assetu. Przebieg synchronizacji:

- `LateUpdate` aktualizuje filtry. W edit mode także collidery, bo `FixedUpdate` tam nie działa.
- W grze collidery aktualizuje `FixedUpdate`. Filtry i collidery mają osobno zapamiętane wersje.
- `MeshCollider` nie przebudowuje się sam: przypisanie to `sharedMesh = null`, a potem nowy mesh.
- `OnEnable` i `OnDisable` od razu przypisują i zdejmują mesh.
- `OnValidate` kontrolera zmienia tylko stan i w edit mode zamawia aktualizację; nie przypisuje mesha.
- Publiczne `Refresh()` synchronizuje cele natychmiast, np. gdy zaraz po zmianie potrzebny jest raycast. Korzystają z niego też setter `Source`, Detach i Attach. Przy wyłączonym kontrolerze i wewnątrz `OnValidate` nic nie robi.
- Gdy `Time.timeScale` wynosi 0, `FixedUpdate` nie działa, więc collidery zmienia wtedy tylko `Refresh()`.
- Opcjonalna optymalizacja: `Physics.BakeMesh` w Jobie i `MeshColliderCookingOptions`.
- Uproszczony collider: drugi kontroler z innym assetem.

Kontroler nie ma publicznej wersji ani `stamp`. Zmianę wykrywa po parze: obiekt `CurrentMesh` i wersja assetu (w stanie detached 0).

### 2.5 Event `OnMeshChanged`

`event System.Action<ProceduralMeshController> OnMeshChanged` oznacza: **odczytaj `CurrentMesh` od nowa**.

| Sytuacja | Event |
|---|---|
| zauważona nowa wersja assetu (attached) | tak |
| zmiana `source` (attached) | tak |
| Detach lub Attach | tak |
| zmiana assetu w stanie detached | nie |
| samo włączenie lub wyłączenie | nie |
| dodanie lub usunięcie celu | nie |

- Event leci po aktualizacji filtrów, jeden raz na zmianę. Collidery w grze mogą dostać zmianę dopiero w następnym `FixedUpdate`.
- Nowy subskrybent sam odczytuje aktualny stan przy podpięciu.
- Zmianę zrobioną przy wyłączonym kontrolerze zgłasza po włączeniu, jeśli mesh różni się od ostatnio zgłoszonego.

Przykład drzwi: `OneSidedDoorCollider` celowo wylicza collidery z wymiarów w `Source`, a nie z mesha. W stanie detached wymiary assetu mogą się różnić od zamrożonego kształtu.

### 2.6 Własność celów

Statyczny rejestr `MeshTargetOwnership` pilnuje, żeby cel dostawał mesh tylko od jednego kontrolera. Obsługują go kontenery celów.

- Kontener zajmuje cel, gdy pierwszy raz przypisuje mu mesh, i zwalnia go, gdy cel znika z listy albo kontroler się wyłącza.
- Wygrywa ten, kto pierwszy zajął cel. Przy ładowaniu sceny nie należy polegać na kolejności włączania.
- Konflikt daje `Debug.LogError` ze wskazaniem obu obiektów, raz na trwający konflikt. Przegrany pomija cel i przejmuje go przy aktualizacji po zwolnieniu.
- Jeśli właściciel nie ma już celu na liście (np. usunięto go w inspektorze, a synchronizacja jeszcze nie nastąpiła), drugi kontroler przejmuje cel bez błędu.
- Rejestr dotyczy tylko kontrolerów z tego modułu. Osobna walidacja w `OnValidate` nie jest potrzebna.

### 2.7 Edytor

- `OnEnable` ponownie przypisuje `CurrentMesh` do celów, bo po przeładowaniu domeny współdzielony mesh powstaje od nowa.
- Niszczenie obiektów: `Destroy` w runtime, `DestroyImmediate` w edit mode.
- `Instantiate(mesh)` w edytorze nie jest używane, ale jeśli kiedyś będzie, trzeba ustawić `hideFlags` jawnie.

## 3. Zasady projektowe

- Brak ukrytego tworzenia instancji, a zamrożenie jest jawne. Odczyt nie tworzy mesha dla kontrolera i nie zamraża kształtu (`SharedMesh` może przy odczycie leniwie zbudować współdzielony mesh).
- Autor assetu implementuje jedną metodę budującą. Jeśli dodaje setter, używa `SetValue`.
- Stan zamrożenia jest decyzją mechaniki gry (`IsDetached`), nie skutkiem ubocznym `enabled`.
- Cienkie, przewidywalne API zamiast wzorca Unity `mesh`/`sharedMesh`.
- Kod zgodny ze studyjnym skillem `bipolar-rules`. Świadomy wyjątek: listy celów jako modyfikowalne `ICollection<T>`.
- Bez `FormerlySerializedAs`: po zmianie nazw pól wartości ustawia się ponownie w inspektorze.

## 4. Lista tasków

Zaznaczone `[x]` oznacza, że rzecz jest w kodzie. Nie oznacza, że została przetestowana.

### Asset

- [x] Klasa bazowa `ProceduralMesh`:
  - [x] abstrakcyjna `BuildMesh(Mesh)`,
  - [x] leniwy `SharedMesh`, przebudowywany tylko po zmianie wersji,
  - [x] `Version` i `MarkDirty()` z `QueuePlayerLoopUpdate()`,
  - [x] `SetValue(ref field, value)`,
  - [x] niszczenie współdzielonego mesha w `OnDisable`.
- [x] `OnValidate` assetu to `Validate()` i `MarkDirty()`; `OnChanged` usunięty.
- [x] Settery w przykładach przez `SetValue` (drzwi, stożek, dysk); w stożku i dysku zwykłe pola i ograniczenia w `Validate()`.
- [x] Podgląd w `ProceduralMeshEditor` pokazuje `SharedMesh`, a Export Mesh zapisuje jego kopię.

### Kontroler

- [x] Cele `MeshFilter` i `MeshCollider` jako `ICollection<T>` w kontenerach `MeshTargets<T>`.
- [x] `Reset()` z `GetComponentsInChildren`.
- [x] `CurrentMesh`.
- [x] `[ExecuteAlways]`.
- [x] Setter `IsDetached` porównujący z faktycznym stanem.
- [x] `Detach()` / `Attach()`: tworzenie i niszczenie własnego mesha, obsługa braku `source`.
- [x] `IsDetached = IsDetached;` w `OnValidate`.
- [x] Jedno pole `isDetached` zamiast `startDetached` i `isDetached`; etykieta i tooltip zależne od trybu.
- [x] Test po połączeniu pól: Start Detached w edit mode, przełączanie w grze, aktywacja nieaktywnego obiektu po `IsDetached = true`.
- [x] Sprzątanie własnego mesha w `OnDestroy`.
- [x] Jedna synchronizacja celów: filtry w `LateUpdate`, collidery w `FixedUpdate` (w edit mode w `LateUpdate`).
- [x] `OnEnable` / `OnDisable`: przypisanie i zdejmowanie mesha.
- [x] Wykrywanie dodanych i usuniętych celów.
- [x] Zmiana `source` aktualizuje cele.
- [x] `OnMeshChanged` zgodnie z tabelą w 2.5.
- [x] Usunąć pustą pętlę `foreach` i zakomentowany kod.

### Własność celów

- [x] Rejestr własności celów z komunikatem błędu (nieprzetestowany).

### Edytor

- [x] Menu kontekstowe assetu **Export Mesh** (`Instantiate(SharedMesh)`, `hideFlags = None`, nazwa z `AssetDatabase.GenerateUniqueAssetPath` i zmiana nazwy przed utworzeniem assetu; do przetestowania w Unity).

### Testy w Unity

- [x] Kompilacja modułu w edytorze Unity (poza edytorem oba assembly się kompilują).
- [x] Zmiana parametru w inspektorze assetu, Undo i Redo, tryb edycji prefaba, collidery w edit mode.
- [x] Zmiana kodu budującego i rekompilacja: widać nową geometrię.
- [x] Rekompilacja, wejście i wyjście z Play Mode, zapis i wczytanie sceny (brak osadzonych meshy w scenie, brak wycieków).
- [x] Kilka kontrolerów na jednym assecie: zmiana parametru aktualizuje wszystkie attached i nie rusza detached.
- [x] Detach, potem zmiana assetu: kształt zamrożony, collider nie wykonuje zbędnego cookingu.
- [x] Attach po detach: powrót do współdzielonego mesha, własny mesh zniszczony.
- [x] Wyłączenie i włączenie komponentu oraz obiektu (pooling) w obu stanach.
- [x] Usunięcie celu z listy z inspektora i z kodu.
- [x] Dwa kontrolery na tym samym `MeshFilter` lub `MeshCollider`: komunikat błędu, brak nadpisywania, przejęcie po zwolnieniu.
- [ ] Po zmianie na `ICollection<T>`: ponownie sprawdzić usuwanie celu z inspektora z Undo, dodawanie i usuwanie z kodu oraz Reset komponentu.

### Opcjonalne / później

- [ ] `Physics.BakeMesh` w Jobie i `MeshColliderCookingOptions`.
- [ ] Obsługa `SkinnedMeshRenderer` (lista celów, `boneWeights`/`bindposes` przy budowaniu, aktualizacja `localBounds`).
- [ ] Wariant budowania dla samej fizyki (bez normalnych i UV).
- [ ] Budowanie z użyciem `MeshData` i Job System.
- [ ] Menedżer colliderów zamiast sprawdzania w każdym kontrolerze (dla setek obiektów).
- [ ] Jawne powiązanie zamrażania dwóch kontrolerów (`LinkFreezeTo`), tylko jeśli okaże się potrzebne.
- [ ] Pomocnik do budowania meshy i README modułu.

## 5. Otwarte pytania

- Czy potrzebny jest osobny wariant budowania dla colliderów (`BuildCollision(Mesh)`), czy uproszczony collider to po prostu inny asset?
- Czy skinned mesh jest realnym przypadkiem, czy tylko "może kiedyś" (wpływa na sygnaturę metody budującej)?
- Czy spodziewana jest duża liczba colliderów (decyduje o `BakeMesh` w Jobie i menedżerze)?
