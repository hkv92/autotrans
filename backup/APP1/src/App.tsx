import { SettingsWindow } from "./components/SettingsWindow";
import { WorkflowOrchestrator } from "./components/WorkflowOrchestrator";
import { SettingsProvider } from "./contexts/SettingsContext";

function App() {
  return (
    <SettingsProvider>
      <WorkflowOrchestrator />
      <SettingsWindow />
    </SettingsProvider>
  );
}

export default App;
