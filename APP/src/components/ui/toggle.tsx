import * as React from "react"
import * as SwitchPrimitives from "@radix-ui/react-switch"
import { cn } from "@/lib/utils"

const Toggle = React.forwardRef<
  React.ElementRef<typeof SwitchPrimitives.Root>,
  React.ComponentPropsWithoutRef<typeof SwitchPrimitives.Root>
>(({ className, ...props }, ref) => (
  <SwitchPrimitives.Root
    ref={ref}
    className={cn(
      "peer h-5 w-8 shrink-0 rounded-full border bg-black/30",
      "border-[rgba(34,197,94,0.45)]",
      "focus:outline-none focus:border-[rgba(34,197,94,0.8)] focus:ring-1 focus:ring-primary/20",
      "focus-visible:ring-2 focus-visible:ring-primary focus-visible:ring-offset-2 focus-visible:ring-offset-background",
      "disabled:cursor-not-allowed disabled:opacity-50",
      "data-[state=checked]:bg-primary/40 data-[state=checked]:border-[rgba(34,197,94,0.8)]",
      className
    )}
    {...props}
  >
    <SwitchPrimitives.Thumb
      className={cn(
        "pointer-events-none block h-3.5 w-3.5 rounded-full bg-[rgba(34,197,94,0.8)] shadow-lg ring-0 transition-transform",
        "data-[state=checked]:translate-x-3.5 data-[state=unchecked]:translate-x-0.5"
      )}
    />
  </SwitchPrimitives.Root>
))
Toggle.displayName = SwitchPrimitives.Root.displayName

export { Toggle }