import socket
import os
import signal
import time
import numpy as np

# Define the output folder
OUTPUT_FOLDER = r"D:\Data\LiverIGT\ptdata\Pt_10122022\IntraOperative\HoloData"

# Predefined file names
FILE_NAMES = [
    "10122022_RightInferiorRidge",
    "10122022_Falciform",
    "10122022_LeftInferiorRidge",
    "10122022_AnteriorSurface"
]

# Define the flip matrix
FLIP_MATRIX = np.array([
    [1, 0, 0, 0],
    [0, 1, 0, 0],
    [0, 0, -1, 0],
    [0, 0, 0, 1]
])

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
    print("\nCtrl+C pressed. Stopping current recording...")
    running = False

def apply_transformation(point):
    # Convert point to homogeneous coordinates
    homogeneous_point = np.append(point, 1)
    # Apply transformation
    transformed_point = FLIP_MATRIX @ homogeneous_point
    # Return to 3D coordinates
    return transformed_point[:3]

def main():
    global running
    UDP_IP = "10.252.4.105" # PC 
    UDP_PORT = 9091

    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    sock.bind((UDP_IP, UDP_PORT))
    sock.settimeout(0.5)  # Set a timeout for the socket

    ensure_dir(OUTPUT_FOLDER)

    for iteration, file_name in enumerate(FILE_NAMES):
        running = True
        points = []
        recording_started = False

        vtk_path = os.path.join(OUTPUT_FOLDER, f"{file_name}.vtk")

        print(f"\nWaiting for data to start recording for file {iteration + 1}: {file_name}.vtk")
        print(f"Data will be saved to: {vtk_path}")
        print("Recording will stop automatically when no data is received for 3 seconds.")
        print("Press Ctrl+C to stop current recording manually.")

        while not recording_started:
            try:
                data, addr = sock.recvfrom(1024)
                decoded_data = data.decode('utf-8')
                x, y, z = map(float, decoded_data.split(','))
                # Apply transformation and convert from meters to millimeters
                transformed_point = apply_transformation(np.array([x, y, z])) * 1000
                points.append(tuple(transformed_point))
                recording_started = True
                print(f"Data received. Starting recording for file {iteration + 1}.")
            except socket.timeout:
                continue

        start_time = time.time()
        last_data_time = start_time

        try:
            while running:
                try:
                    data, addr = sock.recvfrom(1024)
                    decoded_data = data.decode('utf-8')
                    x, y, z = map(float, decoded_data.split(','))
                    # Apply transformation and convert from meters to millimeters
                    transformed_point = apply_transformation(np.array([x, y, z])) * 1000
                    points.append(tuple(transformed_point))
                    last_data_time = time.time()
                    
                    # Update the VTK file periodically (e.g., every 10 points)
                    if len(points) % 10 == 0:
                        write_vtk_file(points, vtk_path)
                        print(f"Recorded {len(points)} points", end='\r')
                except socket.timeout:
                    # If no data received for 1 seconds, consider the recording complete
                    if time.time() - last_data_time > 1:
                        print(f"\nNo data received for 3 seconds. Closing file {iteration + 1}.")
                        break
                    continue

        except Exception as e:
            print(f"An error occurred: {e}")
        finally:
            write_vtk_file(points, vtk_path)  # Ensure final data is written
            print(f"File {iteration + 1} saved to {vtk_path}")
            print(f"Total points recorded: {len(points)}")
            print(f"Recording duration: {time.time() - start_time:.2f} seconds")

        # Short pause before starting the next recording
        time.sleep(2)

    sock.close()
    print("\nAll 4 files have been created. Process complete.")

if __name__ == "__main__":
    signal.signal(signal.SIGINT, signal_handler)
    main()