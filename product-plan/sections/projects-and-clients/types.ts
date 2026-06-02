export type ProjectStatus = 'active' | 'on-hold' | 'completed' | 'archived';
export type TaskType = 'category' | 'deliverable';
export type TaskStatus = 'open' | 'in-progress' | 'done';
export type BudgetType = 'time' | 'money';

export interface Budget {
  type: BudgetType;
  amount: number; // hours when type=time, dollars when type=money
}

export interface HealthIndicators {
  burnPercent: number;
  isOverBudget: boolean;
  daysUntilDeadline: number; // negative = overdue
}

export interface Task {
  id: string;
  projectId: string;
  name: string;
  type: TaskType;
  status: TaskStatus;
  billable: boolean;
  assignee: string | null;
  estimatedHours?: number;
  loggedHours: number;
  dueDate: string | null;
}

export interface Project {
  id: string;
  clientId: string;
  name: string;
  description: string;
  status: ProjectStatus;
  budget: Budget;
  hourlyRate: number;
  loggedHours: number;
  loggedAmount: number;
  billableHours: number;
  startDate: string;
  deadline: string;
  teamMembers: string[];
  tasks: Task[];
  health: HealthIndicators;
}

export interface ProjectTimeSummaryEntry {
  projectId: string;
  projectName: string;
  hours: number;
  amount: number;
}

export interface ClientTimeSummary {
  totalHours: number;
  billableHours: number;
  nonBillableHours: number;
  totalAmount: number;
  byProject: ProjectTimeSummaryEntry[];
}

export interface Client {
  id: string;
  name: string;
  email: string;
  phone: string | null;
  website: string | null;
  industry: string;
  notes: string;
  avatarColor: string;
  createdAt: string;
  projects: Project[];
  timeSummary: ClientTimeSummary;
}

export interface ProjectsAndClientsProps {
  clients: Client[];
  /** Controlled selection: when provided, the parent owns which client is selected. */
  selectedClientId?: string | null;
  /** Called when the user picks a client in the list panel. */
  onSelectClient?: (clientId: string) => void;
  /** Called when user submits the new-client quick-add form */
  onCreateClient?: (client: Omit<Client, 'id' | 'projects' | 'timeSummary' | 'createdAt'>) => void;
  /** Called when user saves an inline edit on a client field */
  onUpdateClient?: (clientId: string, updates: Partial<Pick<Client, 'name' | 'email' | 'phone' | 'website' | 'notes'>>) => void;
  /** Called when user adds a project to a client */
  onCreateProject?: (clientId: string, project: Omit<Project, 'id' | 'tasks' | 'health' | 'loggedHours' | 'loggedAmount' | 'billableHours'>) => void;
  /** Called when user saves an inline edit on a project field */
  onUpdateProject?: (projectId: string, updates: Partial<Pick<Project, 'name' | 'description' | 'budget' | 'hourlyRate' | 'deadline' | 'teamMembers'>>) => void;
  /** Called when user changes a project's status via the status dropdown */
  onUpdateProjectStatus?: (projectId: string, status: ProjectStatus) => void;
  /** Called when user adds a task to a project */
  onCreateTask?: (projectId: string, task: Omit<Task, 'id' | 'loggedHours'>) => void;
  /** Called when user updates a task's fields or status inline */
  onUpdateTask?: (taskId: string, updates: Partial<Pick<Task, 'name' | 'status' | 'assignee' | 'billable' | 'estimatedHours' | 'dueDate'>>) => void;
}
