import type { ReactElement } from "react"
import { Navigate, Route, Routes } from "react-router"

import { AppSidebar } from "@/components/app-sidebar"
import { ConnectionStatus } from "@/components/connection-status"
import {
  SidebarInset,
  SidebarProvider,
  SidebarTrigger,
} from "@/components/ui/sidebar"
import { TooltipProvider } from "@/components/ui/tooltip"
import { driving, factory, pitWall } from "@/lib/modes"
import { DrivingPage } from "@/pages/driving-page"
import { FactoryPage } from "@/pages/factory-page"
import { NotFoundPage } from "@/pages/not-found-page"
import { PitWallPage } from "@/pages/pit-wall-page"

export function App(): ReactElement {
  return (
    <TooltipProvider>
      <SidebarProvider>
        <AppSidebar />
        <SidebarInset>
          <header className="flex h-12 shrink-0 items-center justify-between border-b px-2 pr-4">
            <SidebarTrigger />
            <ConnectionStatus />
          </header>
          <div className="flex-1 p-4">
            <Routes>
              <Route index element={<Navigate to={pitWall.path} replace />} />
              <Route path={driving.path} element={<DrivingPage />} />
              <Route path={pitWall.path} element={<PitWallPage />} />
              <Route path={factory.path} element={<FactoryPage />} />
              <Route path="*" element={<NotFoundPage />} />
            </Routes>
          </div>
        </SidebarInset>
      </SidebarProvider>
    </TooltipProvider>
  )
}
