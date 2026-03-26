import * as React from "react"

import { cn } from "@/lib/utils"

function Input({ className, type, ...props }: React.ComponentProps<"input">) {
  return (
    <input
      type={type}
      data-slot="input"
      className={cn(
        "flex w-full rounded-lg border bg-black/30 px-3 text-sm",
        "h-9",
        "border-[rgba(34,197,94,0.45)]",
        "text-foreground placeholder:text-muted-foreground/50",
        "selection:bg-primary selection:text-primary-foreground",
        "disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50",
        "focus:border-[rgba(34,197,94,0.8)] focus:outline-none focus:ring-1 focus:ring-primary/20",
        "transition-colors",
        className
      )}
      {...props}
    />
  )
}

export { Input }
