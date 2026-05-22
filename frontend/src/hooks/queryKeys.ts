export const qk = {
  clients: (search?: string) => ['clients', search ?? ''] as const,
  client: (clientId: string) => ['client', clientId] as const,
  clientProjects: (clientId: string, showArchived: boolean) =>
    ['clientProjects', clientId, showArchived] as const,
  clientTimeSummary: (clientId: string) => ['clientTimeSummary', clientId] as const,
  dashboard: () => ['dashboard'] as const,
  userPreferences: () => ['userPreferences'] as const,
  projectOptions: () => ['projectOptions'] as const,
};
