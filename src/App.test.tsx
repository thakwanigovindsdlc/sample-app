// (mock) Vitest + React Testing Library tests for App
import { render, screen, fireEvent, waitFor } from '@testing-library/react'
import { rest } from 'msw'
import { setupServer } from 'msw/node'
import App from './App'
import '@testing-library/jest-dom'

const server = setupServer(
  rest.get('http://localhost:5251/api/tasks', (req, res, ctx) => res(ctx.json([]))),
  rest.post('http://localhost:5251/api/tasks', async (req, res, ctx) => {
    const body = await req.json();
    return res(ctx.status(201), ctx.json({ id: '1', title: body.title, isDone: false }));
  }),
  rest.put('http://localhost:5251/api/tasks/1', async (req, res, ctx) => {
    const body = await req.json();
    return res(ctx.json({ id: '1', title: body.title ?? 'Test', isDone: body.isDone ?? false }));
  }),
  rest.delete('http://localhost:5251/api/tasks/1', (req, res, ctx) => res(ctx.status(204)))
)

beforeAll(() => server.listen())
afterEach(() => server.resetHandlers())
afterAll(() => server.close())

describe('App', () => {
  test('renders empty task list', () => {
    render(<App />)
    expect(screen.getByText('Tasks')).toBeInTheDocument()
    expect(screen.getByPlaceholderText('Add a task')).toBeInTheDocument()
  })

  test('adds a task', async () => {
    render(<App />)
    fireEvent.change(screen.getByPlaceholderText('Add a task'), { target: { value: 'New task' } })
    fireEvent.click(screen.getByText('Add'))
    await waitFor(() => expect(screen.getByText('New task')).toBeInTheDocument())
  })

  test('toggles task completion', async () => {
    render(<App />)
    fireEvent.change(screen.getByPlaceholderText('Add a task'), { target: { value: 'Toggle me' } })
    fireEvent.click(screen.getByText('Add'))
    await waitFor(() => expect(screen.getByText('Toggle me')).toBeInTheDocument())
    fireEvent.click(screen.getByLabelText('Toggle me'))
    await waitFor(() => expect(screen.getByLabelText('Toggle me')).toBeChecked())
  })
})