import { SettingsWindow } from "./components/SettingsWindow";
import { SettingsProvider } from "./contexts/SettingsContext";

function App() {
  return (
    <SettingsProvider>
      <SettingsWindow />
    </SettingsProvider>
  );
}

export default App;
