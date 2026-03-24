import { SettingsWindow } from "./components/SettingsWindow";
import { WorkflowOrchestrator } from "./components/WorkflowOrchestrator";
import { VoiceOverlay } from "./components/VoiceOverlay";
import { SettingsProvider } from "./contexts/SettingsContext";

function App() {
  return (
    <SettingsProvider>
      <WorkflowOrchestrator />
      <VoiceOverlay />
      <SettingsWindow />
    </SettingsProvider>
  );
}

export default App;
