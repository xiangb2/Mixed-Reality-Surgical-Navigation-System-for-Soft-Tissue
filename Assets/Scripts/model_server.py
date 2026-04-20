import socket
import struct
import os
import time
import traceback
import numpy as np

# List of specific files to send for the first group (existing)
Nonrigid = [
    "1012_subsrf_Hepatic_Deformed.obj",
    "1012_subsrf_Portal_Deformed.obj",
    "1012_Tumor_Deformed.obj"
]

# List of specific files to send for the second group (new)
Rigid = [
    "1012_subsrf_Hepatic.obj",
    "1012_subsrf_Portal.obj",
    "1012_Tumor.obj"
]

TRANSFORM_FILE = "HoloDatawICP.xform"

def transform_matrix(matrix):

    # Invert the matrix
    inverted_matrix = np.linalg.inv(matrix)

    # Apply the flip matrix
    FLIP_MATRIX = np.array([
    [1, 0, 0, 0],
    [0, 1, 0, 0],
    [0, 0, -1, 0],
    [0, 0, 0, 1]
    ])
    
    return FLIP_MATRIX @ inverted_matrix

def read_and_transform_matrix(file_path):
    with open(file_path, 'r') as f:
        lines = f.readlines()
    
    matrix = np.array([[float(num) for num in line.split()] for line in lines])
    transformed_matrix = transform_matrix(matrix)
    
    print("Original Matrix:")
    print(matrix)
    print("Transformed and Inverted Matrix:")
    print(transformed_matrix)
    
    return transformed_matrix

def matrix_to_string(matrix):
    return '\n'.join([' '.join([f"{num:.6f}" for num in row]) for row in matrix])

def scale_obj(content, scale_factor=1):
    lines = content.decode('utf-8').split('\n')
    scaled_lines = []
    for line in lines:
        if line.startswith('v '):
            parts = line.split()
            scaled_vertices = [parts[0]] + [f"{float(v) * scale_factor:.6f}" for v in parts[1:4]]
            scaled_lines.append(' '.join(scaled_vertices))
        else:
            scaled_lines.append(line)
    return '\n'.join(scaled_lines).encode('utf-8')

def send_file_batch(conn, model_directory1, model_directory2, transform_directory):
    try:
        # Send batch header
        conn.sendall(b'BTCH')
        print("Sent batch header")

        # Send number of files (OBJ files from both groups + 1 transform file)
        total_files = len(Nonrigid) + len(Rigid) + 1
        conn.sendall(struct.pack('!I', total_files))
        print(f"Sending {total_files} files")

        # Read, transform, and send transformation matrix file first
        transform_path = os.path.join(transform_directory, TRANSFORM_FILE)
        transformed_matrix = read_and_transform_matrix(transform_path)
        matrix_string = matrix_to_string(transformed_matrix)
        send_file_content(conn, TRANSFORM_FILE, matrix_string.encode('utf-8'))

        # Send OBJ files from Group 1 (Nonrigid)
        for filename in Nonrigid:
            obj_path = os.path.join(model_directory1, filename)
            send_scaled_obj(conn, obj_path)

        # Send OBJ files from Group 2 (Rigid)
        for filename in Rigid:
            obj_path = os.path.join(model_directory2, filename)
            send_scaled_obj(conn, obj_path)

        print("Successfully sent all files in batch")
    except Exception as e:
        print(f"Error sending file batch: {str(e)}")
        print(traceback.format_exc())

def send_scaled_obj(conn, file_path):
    if not os.path.exists(file_path):
        print(f"File not found: {file_path}")
        return

    with open(file_path, 'rb') as file:
        content = file.read()
    
    scaled_content = scale_obj(content)
    send_file_content(conn, os.path.basename(file_path), scaled_content)

def send_file_content(conn, filename, content):
    # Send filename
    name_bytes = filename.encode('utf-8')
    conn.sendall(struct.pack('!I', len(name_bytes)))
    conn.sendall(name_bytes)
    
    # Send file size
    conn.sendall(struct.pack('!I', len(content)))
    
    # Send file data
    conn.sendall(content)

    print(f"Sent {filename}, size: {len(content)} bytes")

def start_server(host, port, model_directory1, model_directory2, transform_directory):
    while True:
        try:
            with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
                s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
                s.bind((host, port))
                s.listen(1)
                print(f"Server listening on {host}:{port}")
                conn, addr = s.accept()
                conn.settimeout(30)  # 30 second timeout
                with conn:
                    print(f"Connected by {addr}")
                    send_file_batch(conn, model_directory1, model_directory2, transform_directory)
                    while True:
                        # Send keep-alive packet
                        conn.sendall(b'KEEP')
                        print("Sent keep-alive packet")
                        time.sleep(10)
        except socket.timeout:
            print("Connection timed out. Restarting server...")
        except ConnectionResetError:
            print("Connection was reset by the client. Restarting server...")
        except Exception as e:
            print(f"An error occurred: {str(e)}")
            print(traceback.format_exc())
        print("Restarting server in 5 seconds...")
        time.sleep(5)

if __name__ == "__main__":
    HOST = '10.252.4.105'  # Your PC's IP address
    PORT = 9090
    Nonrigid_Path = r'D:\Data\LiverIGT\ptdata\Pt_10122022\IntraOperative\HoloData'
    Rigid_Path = r'D:\Data\LiverIGT\ptdata\Pt_10122022\PreOperative\ConvertedOBJ'  # New directory for the second group
    TRANSFORM_DIRECTORY = r'D:\Data\LiverIGT\ptdata\Pt_10122022\IntraOperative'  # Directory for transform file
    start_server(HOST, PORT, Nonrigid_Path, Rigid_Path, TRANSFORM_DIRECTORY)