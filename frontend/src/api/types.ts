/** DTOs of the FlowLens API (mirrors backend/src/FlowLens.Application). */

export interface CompanyDto {
  name: string
  industry: string
  size: string
  country: string
  city: string
  address: string
  website: string | null
  legalId: string | null
}

export interface UserResponse {
  id: string
  email: string
  firstName: string
  lastName: string
  phone: string
  jobTitle: string
  company: CompanyDto
}

export interface AuthResponse {
  accessToken: string
  expiresAt: string
  user: UserResponse
}

export interface MessageResponse {
  message: string
}

/** RFC 7807 Problem Details; `errors` is present on validation failures (keys like `company.city`). */
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  errors?: Record<string, string[]>
}

/** EF-16: VIDE / EN_ANALYSE / PRÊT / ERREUR / ACCÈS_PERDU. */
export type ProjectStatus = 'Empty' | 'Analyzing' | 'Ready' | 'Failed' | 'AccessLost'

export interface ProjectResponse {
  id: string
  name: string
  description: string | null
  status: ProjectStatus
  /** Null until a repository is linked (Phase 2.2). */
  provider: string | null
  isPrivate: boolean | null
  lastSyncAt: string | null
  createdAt: string
  updatedAt: string
}

export type GitProvider = 'GitHub' | 'GitLab' | 'Bitbucket'

/** Result of POST /projects/{id}/repository/detect (EF-18 to EF-20). */
export interface RepositoryDetection {
  provider: GitProvider
  isSelfHosted: boolean
  host: string
  path: string
  url: string
  isPublic: boolean
  tokenRequired: boolean
  defaultBranch: string | null
}

/** A saved provider token as shown to its owner; the token itself is never sent back. */
export interface CredentialResponse {
  id: string
  provider: GitProvider
  host: string
  externalLogin: string
  status: 'Active' | 'Invalid'
  createdAt: string
  updatedAt: string
}

export interface AddRepositoryResponse {
  repositoryId: string
  syncJobId: string
}

export type SyncJobStatus = 'Pending' | 'Running' | 'Succeeded' | 'Partial' | 'Failed'

export interface SyncResourceProgress {
  name: string
  status: 'Pending' | 'Running' | 'Succeeded' | 'Failed'
  count: number
}

/** A synchronisation of the project's repository, with its progress per resource. */
export interface SyncJobResponse {
  id: string
  projectId: string
  trigger: 'Initial' | 'Manual' | 'Webhook' | 'Scheduled'
  status: SyncJobStatus
  createdAt: string
  startedAt: string | null
  finishedAt: string | null
  resumeAt: string | null
  error: string | null
  resources: SyncResourceProgress[]
}

/** Activity KPIs of a project over a period (GET /projects/{id}/metrics/activity). Null = no data. */
export interface ActivityMetricsResponse {
  projectId: string
  from: string | null
  to: string
  commits: CommitMetrics
  contributors: ContributorMetrics
  pullRequests: PullRequestMetrics
  branches: { total: number; inactive: number }
  ci: { runs: number; successRate: number | null; medianDurationMinutes: number | null }
  issues: { opened: number; closed: number; resolutionHours: number | null; openBugs: number }
  releases: { count: number; medianIntervalDays: number | null }
}

export interface CommitMetrics {
  total: number
  averageSize: number
  additions: number
  deletions: number
  heatmap: HeatmapCell[]
}

/** dayOfWeek: 0 = Monday … 6 = Sunday; hour in the requested time zone. */
export interface HeatmapCell {
  dayOfWeek: number
  hour: number
  count: number
}

export interface ContributorMetrics {
  active: number
  distribution: { author: string; commits: number; share: number }[]
  topShare: number | null
  busFactor: number
  activeDays: number
}

/** opened: created in the period; outcomes: what they became (adds up to opened); merged: merged in the period. */
export interface PullRequestMetrics {
  opened: number
  outcomes: { merged: number; closed: number; open: number }
  merged: number
  closedWithoutMerge: number
  openNow: number
  cycleTimeHours: number | null
  timeToFirstReviewHours: number | null
  reviewToMergeHours: number | null
  medianSize: number | null
  sizes: { s: number; m: number; l: number; xl: number }
  mergedWithoutReviewRate: number | null
}

/** Weekly series (GET /projects/{id}/metrics/timeseries); weekStart = Monday 00:00 UTC. */
export interface TimeseriesPoint {
  weekStart: string
  commits: number
  additions: number
  deletions: number
  mergedPullRequests: number
  pipelines: number
}

export interface TimeseriesResponse {
  points: TimeseriesPoint[]
}

export type DoraKey =
  | 'deploymentFrequency'
  | 'changeLeadTime'
  | 'changeFailureRate'
  | 'failedDeploymentRecoveryTime'
  | 'deploymentReworkRate'

export type DoraBasis = 'DIRECT' | 'PROXY' | 'INSUFFICIENT_DATA' | 'UNAVAILABLE'

/** value is null when basis is INSUFFICIENT_DATA (events out of required) or UNAVAILABLE (see reason). */
export interface DoraMetric {
  key: DoraKey
  value: number | null
  unit: 'per_week' | 'hours' | 'percent'
  basis: DoraBasis
  level: 'ELITE' | 'HIGH' | 'MEDIUM' | 'LOW' | null
  events: number
  required: number
  reason: string | null
}

/** The five DORA metrics (GET /projects/{id}/metrics/dora). */
export interface DoraMetricsResponse {
  projectId: string
  from: string | null
  to: string
  deploymentSource: 'DEPLOYMENTS' | 'RELEASES' | 'PIPELINES' | 'UNAVAILABLE'
  metrics: DoraMetric[]
}
