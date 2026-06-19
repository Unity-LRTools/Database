# Smith Database

A lightweight, fully editor-integrated database system for Unity, built on top of `ScriptableObject`. Define your data, register your repositories, and manage everything through a custom editor window.

**Namespace:** `LRT.Smith.Database`

---

## Opening the Window

`Menu > Smith > Database`

---

## Core Concepts

### Data

Your data entries are plain `ScriptableObject`-based classes:

- Must inherit from `Data`
- `Data` itself inherits from `ScriptableObject`
- `Data` provides a built-in `string id` field used to uniquely identify each entry

### Repository

Your database containers:

- Must inherit from `LazySingletonScriptableObject<T>`
- Must implement `IRepository<T>`
- Must expose a `List<TItem>` field decorated with `[Entries]` and `[SerializeField]`
- As a `LazySingleton`, the repository is itself a `ScriptableObject` and is accessed via `RepositoryName.Instance`

### Generated Classes

`Data` and `Repository` classes are marked `partial` and are auto-generated from the **Create** tool, available in the **Master** tab of the Database window.

---

## Attributes

| Attribute | Description |
|---|---|
| `[Flex(int)]` | Defines the relative column width (flex ratio) of the field in the database table view. |
| `[FK(typeof(TRepository))]` | Marks the field as a foreign key referencing another repository. Pairs well with a computed property to resolve the referenced object. |

### Example: Foreign Key Usage

```csharp
[Flex(1), FK(typeof(ItemRepository))] 
public string item_id;

public ItemData Item => ItemRepository.Instance.GetById(item_id);
```

---

## Editor Window

### Master Tab

- Use the **Create** tool to generate new `Data` and `Repository` partial classes.

### Preferences Tab

Configure default values used by the database view:

- **Width slider** — base column width
- **Height slider** — row height

Column sizes are computed proportionally based on each field's `[Flex]` value.

### Entries

- **Create** button — add a new entry to the selected repository.
- **Context menu** (click on an entry):
  - **Update**
  - **Duplicate**
  - **Delete**

---

## Custom Field Drawers

Customize how specific types (or categories of types) are rendered in the database table via `FieldDrawerRegistry`.

### Registering Drawers

```csharp
[InitializeOnLoad]
public static class MyDrawers
{
    static MyDrawers()
    {
        // Register a drawer for a specific type
        Register<MyType>(
            (label, v) => EditorGUILayout.LabelField(label, v ?? "", centeredField),
            (rect, label, v) => EditorGUI.LabelField(rect, label, v ?? "", centeredField));

        // Register a fallback drawer for a category of types
        RegisterFallback(
            t => Predicate(t),
            (label, type, value) => GUIListLayout(value),
            (rect, label, type, value) => GUIList(rect, value));
    }
}
```

### Displaying Fields

```csharp
// Layout version
FieldDrawerRegistry.Display(label, type, value);

// Rect version (for custom layouts, e.g. inside ReorderableList)
FieldDrawerRegistry.Display(rect, label, type, value);
```

---

## API Reference

### `IReadOnlyRepository<out T>` where `T : Data`

| Method | Description |
|---|---|
| `T GetById(string id)` | Returns the entry with the given id, or `null` if not found. |
| `IReadOnlyList<T> GetAll()` | Returns all entries in the repository. |
| `bool Exists(string id)` | Returns whether an entry with the given id exists. |

### `IRepository<T>` extends `IReadOnlyRepository<T>`

| Method | Description |
|---|---|
| `List<T> GetByIds(params string[] ids)` | Returns all the entries specified by the ids in params. |
| `T Create(T entry)` | Adds a new entry to the repository. |
| `T UpdateOne(T updated)` | Updates an existing entry. |
| `T Upsert(T entry)` | Creates the entry if it doesn't exist, otherwise updates it. |
| `bool Delete(string id)` | Removes the entry with the given id. Returns whether the deletion succeeded. |