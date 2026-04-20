import socket
import os
import signal
from datetime import datetime

# Define the output folder and file name
OUTPUT_FOLDER = r"C:\HoloLens2Origin\Assets\Scripts"
OUTPUT_FILE_NAME = "stylus_positions_1.vtk"

def ensure_dir(directory):
    if not os.path.exists(directory):
        os.makedirs(directory)

def write_vtk_file(points, vtk_path):
    with open(vtk_path, 'w') as vtk_file:
        vtk_file.write("# vtk DataFile Version 3.0\n")
        vtk_file.write("Stylus tip positions\n")
        vtk_file.write("ASCII\n")
        vtk_file.write("DATASET POLYDATA\n")
        vtk_file.write(f"POINTS {len(points)} float\n")
        for point in points:
            vtk_file.write(f"{point[0]} {point[1]} {point[2]}\n")

        vtk_file.write(f"VERTICES {len(points)} {len(points) * 2}\n")
        for i in range(len(points)):
            vtk_file.write(f"1 {i}\n")

def signal_handler(sig, frame):
    global running
    print("\nCtrl+C pressed. Stopping recording...")
    running = False

def main():
    global running
    running = True

    UDP_IP = "10.71.230.226"
    UDP_PORT = 9091

    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    sock.bind((UDP_IP, UDP_PORT))
    sock.settimeout(0.5)  # Set a timeout for the socket

    ensure_dir(OUTPUT_FOLDER)
    vtk_path = os.path.join(OUTPUT_FOLDER, OUTPUT_FILE_NAME)

    print(f"Recording started. Data will be saved to: {vtk_path}")
    print("Press Ctrl+C to stop recording.")

    points = []

    try:
        while running:
            try:
                data, addr = sock.recvfrom(1024)
                decoded_data = data.decode('utf-8')
                
                # Parse the received data
                stylus_tip_position = list(map(float, decoded_data.split(',')))

                points.append(tuple(stylus_tip_position))

                # Update the VTK file periodically (e.g., every 10 points)
                if len(points) % 10 == 0:
                    write_vtk_file(points, vtk_path)
                    print(f"Recorded {len(points)} points", end='\r')
            except socket.timeout:
                continue  # This allows checking the running flag regularly

    except Exception as e:
        print(f"An error occurred: {e}")
    finally:
        sock.close()
        write_vtk_file(points, vtk_path)  # Ensure final data is written
        print(f"\nFinal data saved to {vtk_path}")
        print(f"Total points recorded: {len(points)}")

if __name__ == "__main__":
    signal.signal(signal.SIGINT, signal_handler)
    main()