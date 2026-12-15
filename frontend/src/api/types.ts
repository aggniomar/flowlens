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
