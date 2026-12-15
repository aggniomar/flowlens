import { registerSchema, toCompanyDto, type RegisterForm } from './schemas'

const valid: RegisterForm = {
  firstName: 'Omar',
  lastName: 'Aggni',
  email: 'omar@example.com',
  password: 'Secret#2026',
  confirmPassword: 'Secret#2026',
  phone: '+212 6 12 34 56 78',
  jobTitle: 'Développeur',
  company: {
    name: 'Acme',
    industry: 'Logiciel',
    size: '11-50',
    country: 'Maroc',
    city: 'Rabat',
    address: '1 rue X',
    website: '',
    legalId: '',
  },
}

const errorPaths = (data: RegisterForm) =>
  registerSchema.safeParse(data).error?.issues.map((issue) => issue.path.join('.')) ?? []

describe('registerSchema', () => {
  it('accepts a complete form', () => {
    expect(registerSchema.safeParse(valid).success).toBe(true)
  })

  it('requires the company section', () => {
    expect(errorPaths({ ...valid, company: { ...valid.company, name: '', city: '' } })).toEqual(
      expect.arrayContaining(['company.name', 'company.city']),
    )
  })

  it('enforces the password rules', () => {
    expect(errorPaths({ ...valid, password: 'weakpass', confirmPassword: 'weakpass' })).toContain(
      'password',
    )
  })

  it('checks that both passwords match', () => {
    expect(errorPaths({ ...valid, confirmPassword: 'Other#2026' })).toContain('confirmPassword')
  })

  it('rejects a website without http(s)', () => {
    expect(errorPaths({ ...valid, company: { ...valid.company, website: 'acme.ma' } })).toContain(
      'company.website',
    )
  })
})

describe('toCompanyDto', () => {
  it('turns empty optional fields into null', () => {
    expect(toCompanyDto(valid.company)).toMatchObject({ website: null, legalId: null })
  })
})
