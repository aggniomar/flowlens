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
