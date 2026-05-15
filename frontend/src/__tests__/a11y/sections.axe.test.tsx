import { describe, it, expect } from 'vitest'
import { render } from '@testing-library/react'
import { axe } from 'vitest-axe'
import { MemoryRouter } from 'react-router-dom'
import { DashboardStub } from '../../pages/sections/DashboardStub'
import { TimeTrackerStub } from '../../pages/sections/TimeTrackerStub'
import { ProjectsStub } from '../../pages/sections/ProjectsStub'
import { ReportsStub } from '../../pages/sections/ReportsStub'
import { TeamStub } from '../../pages/sections/TeamStub'
import { NotificationsStub } from '../../pages/sections/NotificationsStub'
import { NotFoundStub } from '../../pages/NotFoundStub'

const axeOptions = {
  runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'] },
} as const

describe('Section stubs a11y', () => {
  it('DashboardStub has no WCAG 2.1 AA violations', async () => {
    const { container } = render(<MemoryRouter><DashboardStub /></MemoryRouter>)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('TimeTrackerStub has no WCAG 2.1 AA violations', async () => {
    const { container } = render(<MemoryRouter><TimeTrackerStub /></MemoryRouter>)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('ProjectsStub has no WCAG 2.1 AA violations', async () => {
    const { container } = render(<MemoryRouter><ProjectsStub /></MemoryRouter>)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('ReportsStub has no WCAG 2.1 AA violations', async () => {
    const { container } = render(<MemoryRouter><ReportsStub /></MemoryRouter>)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('TeamStub has no WCAG 2.1 AA violations', async () => {
    const { container } = render(<MemoryRouter><TeamStub /></MemoryRouter>)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('NotificationsStub has no WCAG 2.1 AA violations', async () => {
    const { container } = render(<MemoryRouter><NotificationsStub /></MemoryRouter>)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })

  it('NotFoundStub has no WCAG 2.1 AA violations', async () => {
    const { container } = render(<MemoryRouter><NotFoundStub /></MemoryRouter>)
    expect(await axe(container, axeOptions)).toHaveNoViolations()
  })
})
