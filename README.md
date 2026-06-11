# QuestEngine

QuestEngine is a cross-platform desktop application, interactive player, and visual editor designed for creating and playing non-linear text quests and visual novels. 

Built using **C#** and **Avalonia UI** with the **MVVM** pattern (via **ReactiveUI**), the engine features a dynamic node graph editor and offline artificial intelligence integration powered by a local **Ollama** server running **Llama 3**.

---

## 🎮 Features

The application operates in two distinct modes:

### 1. Interactive Player Mode (Play Mode)
- **Fluid Visuals:** Renders background scenes and positions character sprites dynamically.
- **History Rollback:** Includes a "one-step-back" navigation mechanism to allow players to undo decisions and explore alternative story branches.
- **Local AI Character Interactions:** Players can chat freely with virtual characters. The character's behavior is guided by a system prompt (personality definition).
- **Quest Objectives with LLMs:** In quest-specific AI scenes, characters hold hidden keywords or secret information, releasing them only when the player steers the conversation successfully.
- **Password Gates:** Static puzzle checkpoints requiring password verification to unlock subsequent routes.

### 2. Visual Story Constructor (Editor Mode)
- **Node-Based Canvas:** Visualizes the story structure as a directed graph where scenes are cards and transitions are directed arrows.
- **Automated Node Layout:** Arranges complex networks into structured vertical hierarchies automatically.
- **Integrated AI Drafting Assistant:** Authors can prompt the built-in LLM to generate plot continuations, design password-based riddles, or draft character personality prompts.
- **Draft Refinement System:** A dedicated staging panel allowing creators to iteratively tweak AI-generated drafts using feedback loops before committing changes to the production JSON.

---

## 🛠️ Technical Stack & Architecture

- **Language:** C# (.NET 8.0)
- **GUI Framework:** Avalonia UI (XAML, cross-platform)
- **Reactive Extensions:** ReactiveUI (binding, change notifications, reactive commands)
- **Serialization:** System.Text.Json (declarative polymorphic serialization)
- **AI Integration:** Ollama API (Local Llama 3 model)
- **Testing:** xUnit

---

## 📐 Key Technical Highlights

### 1. Declarative Polymorphic Serialization
The story graph contains diverse node types derived from a common abstract `BaseScene`. Traditional custom JSON converters can introduce high maintenance overhead. This project utilizes native .NET polymorphism attributes to serialize and deserialize derived node types seamlessly:

```csharp
[JsonPolymorphic(TypeDiscriminatorPropertyName = "Type")]
[JsonDerivedType(typeof(StoryScene), typeDiscriminator: "story")]
[JsonDerivedType(typeof(AiScene), typeDiscriminator: "ai")]
[JsonDerivedType(typeof(PasswordScene), typeDiscriminator: "password")]
[JsonDerivedType(typeof(EndScene), typeDiscriminator: "end")]
public abstract class BaseScene : ReactiveObject
{
    // Common properties (Id, Title, Text, PathToBackground, PathToSprites)
}
```
This guarantees type safety and structural integrity of the JSON files without requiring complex external parsers.

### 2. Automatic Graph Layout Algorithm
To prevent visual clutter on the editor canvas, a custom automatic layout algorithm was developed using a Breadth-First Search (BFS) strategy:
- **Depth Map Generation:** Starting from the root node (ID: 1), the algorithm traverses child nodes, calculating and storing their logical distance (depth index) in a depth dictionary.
- **Cycle Prevention:** Visited nodes are tracked to prevent infinite loops in non-linear or backward-linked stories.
- **Column Sorting:** Unreachable/isolated nodes are grouped into a default column. Active columns are sorted by node IDs to maintain structural consistency.
- **Coordinate Calculation:** Physical coordinates are programmatically mapped based on column indexes and row steps:
  ```csharp
  scenesInCol[i].VisualX = colIndex * colWidth + 20;
  scenesInCol[i].VisualY = i * rowHeight + startY;
  ```

### 3. Local LLM Context Management & Backtracking
To maintain story coherence during AI generations, the editor performs recursive backtracking:
- Before querying Llama 3, the system traverses the directed graph backward from the current scene to the entry point.
- It compiles a structured chronological log of player actions and dialogue history.
- This historical context is supplied directly to the local Ollama API (`http://localhost:11434/api/generate`) alongside the generation request, ensuring narrative consistency.

---

## 🧪 Quality Assurance & Testing

The core logic of the engine is covered by an automated test suite using **xUnit** (`QuestEngine.Tests`).

---

## 🚀 Installation & Setup

### Prerequisites
1. Install the [.NET SDK 8.0](https://dotnet.microsoft.com/download) or higher.
2. Install [Ollama](https://ollama.com/) locally.
3. Download the Llama 3 model in your command line:
   ```bash
   ollama pull llama3
   ```

### Execution Steps
1. Clone the repository:
   ```bash
   git clone https://github.com/i7776/QuestEngine.git
   cd QuestEngine
   ```
2. Make sure the local Ollama daemon is running.
3. Run the application:
   ```bash
   dotnet run --project QuestEngine
   ```
