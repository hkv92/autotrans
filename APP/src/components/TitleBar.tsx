import { getCurrentWindow } from "@tauri-apps/api/window";
import { Minus, X } from "lucide-react";

interface TitleBarProps {
  title?: string;
}

/** Thanh tiêu đề tự vẽ (cửa sổ không viền). Nút X chỉ ẩn cửa sổ, thoát hẳn qua menu khay. */
export function TitleBar({ title = "AutoTrans" }: TitleBarProps) {
  const appWindow = getCurrentWindow();

  return (
    <div className="flex items-center justify-between h-10 px-3 select-none shrink-0">
      <div className="relative flex-1 h-full flex items-center">
        <div className="absolute inset-0" data-tauri-drag-region />
        <span className="relative pointer-events-none text-[13px] font-bold tracking-wide text-ink">
          {title}
        </span>
      </div>

      <div className="flex items-center gap-2">
        <button className="neu-icon" title="Thu nhỏ" onClick={() => appWindow.minimize()}>
          <Minus size={13} />
        </button>
        <button className="neu-icon is-close" title="Ẩn xuống khay" onClick={() => appWindow.close()}>
          <X size={13} />
        </button>
      </div>
    </div>
  );
}
