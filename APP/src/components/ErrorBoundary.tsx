import { AlertCircle, RefreshCw } from "lucide-react";
import React from "react";
import { ErrorBoundary as ReactErrorBoundary, type FallbackProps } from "react-error-boundary";

function ErrorFallback({ error, resetErrorBoundary }: FallbackProps) {
  return (
    <div className="h-screen flex flex-col items-center justify-center gap-4 p-8">
      <AlertCircle className="w-10 h-10 text-red-600" />
      <div className="text-center">
        <h2 className="text-[15px] font-bold">Đã xảy ra lỗi</h2>
        <p className="mt-1 text-[12px] text-gray-500 max-w-md">
          {(error instanceof Error && error.message) || "Lỗi không xác định"}
        </p>
      </div>
      <button className="nb-btn text-[12px]" onClick={resetErrorBoundary}>
        <RefreshCw size={13} />
        Thử lại
      </button>
    </div>
  );
}

interface AppErrorBoundaryProps {
  children: React.ReactNode;
  onError?: (error: unknown, errorInfo: React.ErrorInfo) => void;
  onReset?: () => void;
}

export function AppErrorBoundary({ children, onError, onReset }: AppErrorBoundaryProps) {
  return (
    <ReactErrorBoundary
      FallbackComponent={ErrorFallback}
      onError={(error, errorInfo) => {
        console.error("Error caught by boundary:", error, errorInfo);
        onError?.(error, errorInfo);
      }}
      onReset={onReset}
    >
      {children}
    </ReactErrorBoundary>
  );
}
