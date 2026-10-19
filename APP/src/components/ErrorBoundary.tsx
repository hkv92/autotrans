import { AlertCircle, RefreshCw } from 'lucide-react';
import React from 'react';
import { ErrorBoundary as ReactErrorBoundary, type FallbackProps } from 'react-error-boundary';
import { Button } from './ui/button';

type ErrorFallbackProps = FallbackProps;

function ErrorFallback({ error, resetErrorBoundary }: ErrorFallbackProps) {
  return (
    <div className="flex flex-col items-center justify-center min-h-[200px] p-8 space-y-4">
      <AlertCircle className="w-12 h-12 text-destructive" />
      <div className="text-center space-y-2">
        <h2 className="text-lg font-semibold">Đã xảy ra lỗi</h2>
        <p className="text-sm text-muted-foreground max-w-md">
          {(error instanceof Error && error.message) || 'Lỗi không xác định'}
        </p>
      </div>
      <Button
        onClick={resetErrorBoundary}
        variant="outline"
        size="sm"
        className="gap-2"
      >
        <RefreshCw className="w-4 h-4" />
        Thử lại
      </Button>
    </div>
  );
}

interface AppErrorBoundaryProps {
  children: React.ReactNode;
  fallback?: React.ComponentType<ErrorFallbackProps>;
  onError?: (error: unknown, errorInfo: React.ErrorInfo) => void;
  onReset?: () => void;
}

export function AppErrorBoundary({
  children,
  fallback = ErrorFallback,
  onError,
  onReset
}: AppErrorBoundaryProps) {
  return (
    <ReactErrorBoundary
      FallbackComponent={fallback}
      onError={(error, errorInfo) => {
        console.error('Error caught by boundary:', error, errorInfo);
        if (onError) {
          onError(error, errorInfo);
        }
      }}
      onReset={onReset}
    >
      {children}
    </ReactErrorBoundary>
  );
}

// Settings-specific error boundary
export function SettingsErrorBoundary({ children }: { children: React.ReactNode }) {
  return (
    <AppErrorBoundary
      onError={(error) => {
        console.error('Settings error:', error);
      }}
      onReset={() => {
        window.location.reload();
      }}
    >
      {children}
    </AppErrorBoundary>
  );
}
