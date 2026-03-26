import { cva, type VariantProps } from "class-variance-authority"
import { Slot } from "@radix-ui/react-slot"
import * as React from "react"

import { cn } from "@/lib/utils"

const buttonVariants = cva(
  "inline-flex items-center cursor-pointer justify-center gap-2 whitespace-nowrap rounded-lg text-sm font-medium transition-all disabled:pointer-events-none disabled:opacity-50 [&_svg]:pointer-events-none [&_svg:not([class*='size-'])]:size-4 shrink-0 [&_svg]:shrink-0 outline-none focus-visible:border-primary/30 focus-visible:ring-1 focus-visible:ring-primary/20",
  {
    variants: {
      variant: {
        // Primary - Mint green (miniTool style)
        default:
          "bg-primary/15 border border-primary/20 text-primary hover:bg-primary/25",
        // Destructive - Red
        destructive:
          "bg-red-500/15 border border-red-500/20 text-red-400 hover:bg-red-500/25",
        // Outline
        outline:
          "border border-border/50 bg-black/30 hover:bg-white/5 hover:border-primary/20",
        // Secondary - Green
        secondary:
          "bg-green-500/10 border border-green-500/20 text-green-400 hover:bg-green-500/20",
        // Ghost
        ghost:
          "hover:bg-white/5 text-foreground/70 hover:text-foreground",
        // Link
        link: "text-primary underline-offset-4 hover:underline",
      },
      size: {
        default: "h-9 px-3 py-1.5 has-[>svg]:px-2.5",
        sm: "h-8 rounded-md gap-1.5 px-2.5 has-[>svg]:px-2",
        lg: "h-10 rounded-lg px-4 has-[>svg]:px-3",
        icon: "size-9",
      },
    },
    defaultVariants: {
      variant: "default",
      size: "default",
    },
  }
)

function Button({
  className,
  variant,
  size,
  asChild = false,
  ...props
}: React.ComponentProps<"button"> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean
  }) {
  const Comp = asChild ? Slot : "button"

  return (
    <Comp
      data-slot="button"
      className={cn(buttonVariants({ variant, size, className }))}
      {...props}
    />
  )
}

export { Button, buttonVariants }
