// Simple toast hook - stub implementation
// For production, consider using sonner or react-hot-toast

export interface ToastProps {
  title: string;
  description?: string;
  variant?: "default" | "destructive";
}

export function useToast() {
  const toast = ({ title, description, variant = "default" }: ToastProps) => {
    // Simple alert for now - can be replaced with proper toast library
    const message = description ? `${title}\n${description}` : title;
    
    if (variant === "destructive") {
      console.error(message);
      alert(`Error: ${message}`);
    } else {
      console.log(message);
      alert(message);
    }
  };

  return { toast };
}
