import { invoke } from "@tauri-apps/api/core";
import type { ShortcutBinding, BindingResponse } from "@/types/settings";
import { logger } from "@/lib/logger";

/** Lay tat ca phim tat hien tai (tra {} neu loi). */
export async function getBindings(): Promise<Record<string, ShortcutBinding>> {
  try {
    return await invoke<Record<string, ShortcutBinding>>("get_bindings");
  } catch (error) {
    logger.error("Failed to get bindings:", error);
    return {};
  }
}

async function bindingCommand(
  command: "change_binding" | "reset_binding",
  args: Record<string, unknown>
): Promise<BindingResponse> {
  try {
    return await invoke<BindingResponse>(command, args);
  } catch (error) {
    logger.error(`Failed to ${command}:`, error);
    return { success: false, binding: null, error: String(error) };
  }
}

export const changeBinding = (id: string, binding: string) =>
  bindingCommand("change_binding", { id, binding });

export const resetBinding = (id: string) => bindingCommand("reset_binding", { id });

/** Tam ngat moi phim tat de bat to hop moi. */
export async function suspendBinding(): Promise<void> {
  try {
    await invoke("suspend_binding");
  } catch (error) {
    logger.error("Failed to suspend binding:", error);
  }
}

/** Bat lai phim tat theo cai dat da luu. */
export async function resumeBinding(): Promise<void> {
  try {
    await invoke("resume_binding");
  } catch (error) {
    logger.error("Failed to resume binding:", error);
  }
}
